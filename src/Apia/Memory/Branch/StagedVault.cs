using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>Read access to the entities of type T as a branch sees them: staged changes over the store.</summary>
/// <remarks>
/// A read by id notes the version found or the absence, which the commit checks. Reads through All and Matching
/// note nothing.
/// </remarks>
public sealed class StagedVault<T>(IStore<T> store, Staged<T> staged, IIdentity<T> identity)
    : IVault<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id) =>
        staged.Latest.Entities()
            .TryGetValue(id, out var entity)
                ? entity
                // Absence the branch staged itself goes unnoted, so reading back its own delete keeps the commit fresh.
                : staged.Removed.Contains(id)
                    ? new NotFound(id)
                    : await store.Entity(id) is { Value: Versioned<T> stored } ? NotedEntity(stored) : NotedAbsence(id);

    public IAsyncEnumerable<T> All() => Overlay(store.All(), _ => true);

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Overlay(
            store.Matching(conditions),
            Satisfying(conditions)
        );

    private T NotedEntity(Versioned<T> stored)
    {
        staged.Read[identity.Of(stored.Entity)] = stored.Version;
        return stored.Entity;
    }

    private NotFound NotedAbsence(Guid id)
    {
        staged.Absent.Add(id);
        return new NotFound(id);
    }

    /// <summary>
    /// The conditions as one test, applied to what the branch staged and compiled at its first use, so a read
    /// over a type the branch staged nothing of compiles nothing.
    /// </summary>
    private static Func<T, bool> Satisfying(IReadOnlyCollection<Expression<Func<T, bool>>> conditions)
    {
        var compiled = new Lazy<List<Func<T, bool>>>(() =>
            conditions.Select(condition => condition.Compile())
                .ToList()
        );
        return entity => compiled.Value.All(satisfied => satisfied(entity));
    }

    private async IAsyncEnumerable<T> Overlay(IAsyncEnumerable<T> stored, Func<T, bool> satisfied)
    {
        // The staged entities as they stand when the stream opens.
        var saved = staged.Latest.Entities()
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        var seen = new HashSet<Guid>();
        await foreach (var entity in stored)
        {
            var id = identity.Of(entity);
            if (staged.Removed.Contains(id) && !saved.ContainsKey(id))
                continue;
            seen.Add(id);
            if (!saved.TryGetValue(id, out var replacement))
                yield return entity;
            else if (satisfied(replacement))
                yield return replacement;
        }
        foreach (var addition in saved)
            if (!seen.Contains(addition.Key) && satisfied(addition.Value))
                yield return addition.Value;
    }
}
