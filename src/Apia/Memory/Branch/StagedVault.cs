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
public sealed class StagedVault<T>(IStore<T> store, IStagedEntries<T> staged, IIdentity<T> identity)
    : IVault<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => Entity(id, staged.Writes());

    public IAsyncEnumerable<T> All() => Overlay(store.All(), _ => true);

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Overlay(
            store.Matching(conditions),
            Satisfying(conditions)
        );

    /// <summary>The entity under this id as the branch staged it, else as the store holds it, noting what the store answered.</summary>
    private async Task<OneOf<T, NotFound>> Entity(Guid id, StagedWrites<T> writes) =>
        writes.Saved.TryGetValue(id, out var entity)
            ? entity
            // Absence the branch staged itself goes unnoted, so reading back its own delete keeps the commit fresh.
            : writes.Removed.Contains(id)
                ? new NotFound(id)
                : await store.Entity(id) is { Value: Versioned<T> stored } ? NotedEntity(stored) : NotedAbsence(id);

    private T NotedEntity(Versioned<T> stored)
    {
        staged.Note(
            identity.Of(stored.Entity),
            stored.Version
        );
        return stored.Entity;
    }

    private NotFound NotedAbsence(Guid id)
    {
        staged.Note(
            id,
            new None(typeof(T))
        );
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
        var writes = staged.Writes();
        var saved = writes.Saved
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        var seen = new HashSet<Guid>();
        await foreach (var entity in stored)
        {
            var id = identity.Of(entity);
            if (writes.Removed.Contains(id) && !saved.ContainsKey(id))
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
