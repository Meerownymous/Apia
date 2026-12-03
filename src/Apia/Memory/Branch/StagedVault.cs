using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// Read access to the entities of type T as a branch sees them: what it staged, layered over what the
/// store holds. Reading by id notes what the store answered — the version of the entity it held, or
/// that it held none — which is what a commit compares against. An id answered as absent is noted the
/// same way a found one is, so that two branches creating the same entity is a stale commit for the
/// second rather than a silent overwrite.
/// <para>
/// Reading through <see cref="All"/> or <see cref="Matching"/> notes nothing, so streaming a type does
/// not make every entity of it a candidate for a stale commit, nor every entity that arrives in it.
/// </para>
/// </summary>
public sealed class StagedVault<T>(IStore<T> store, Staged<T> staged, IIdentity<T> identity)
    : IVault<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id)
    {
        if (staged.Latest.Entities().TryGetValue(id, out var entity))
            return entity;
        // A removal the branch staged itself is absence of its own making, and the store still holds the
        // entity until the commit writes. Noting it would make every branch that reads back its own
        // delete stale against the entity it is deleting.
        if (staged.Removed.Contains(id))
            return new NotFound();
        return (await store.Entity(id))
            .Match<OneOf<T, NotFound>>(stored => NotedEntity(stored), _ => NotedAbsence(id));
    }

    public IAsyncEnumerable<T> All() => Overlay(store.All(), _ => true);

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => Overlay(store.Matching(conditions), Satisfying(conditions));

    private T NotedEntity(Versioned<T> stored)
    {
        staged.Read[identity.Of(stored.Entity)] = stored.Version;
        return stored.Entity;
    }

    private NotFound NotedAbsence(Guid id)
    {
        staged.Absent.Add(id);
        return new NotFound();
    }

    /// <summary>
    /// The conditions as one test, every one of them compiled once. What the store sent back already
    /// satisfies them, so only what this branch staged over it is tested here.
    /// </summary>
    private static Func<T, bool> Satisfying(IReadOnlyCollection<Expression<Func<T, bool>>> conditions)
    {
        var compiled = conditions.Select(condition => condition.Compile()).ToList();
        return entity => compiled.All(satisfied => satisfied(entity));
    }

    private async IAsyncEnumerable<T> Overlay(IAsyncEnumerable<T> stored, Func<T, bool> satisfied)
    {
        // Taken as it stands when the stream opens, so that a branch staging entities while it streams
        // sees what it had staged by the time the stream opened.
        var saved = staged.Latest.Entities().ToDictionary(entry => entry.Key, entry => entry.Value);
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
