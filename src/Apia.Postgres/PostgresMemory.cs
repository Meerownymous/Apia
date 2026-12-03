using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Vault;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// A memory holding its entities in Postgres through Marten. Moving to SQL is a change of composition
/// and nothing else: the identities are the same ones every other backend is composed from.
/// <para>
/// Marten decides for itself which member of an entity carries its id. The document store handed in
/// here must be configured so that it agrees with the identities — Apia does not configure Marten.
/// </para>
/// <para>
/// Commit atomicity: a commit is one serializable Marten transaction across every entity type it
/// touches, so it either happens entirely or not at all, and two commits competing for one entity end
/// as one committed and one stale. Reads through a branch stay outside that transaction.
/// </para>
/// </summary>
public sealed class PostgresMemory : IMemory
{
    private readonly IMemory memory;

    public PostgresMemory(IDocumentStore store, IIdentities identities, IOverrides overrides)
        => memory = new ComposedMemory(
            new PostgresVaults(store),
            new PostgresBranches(store, identities, overrides),
            overrides);

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => memory.Aggregate(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => memory.Projection(query);

    public IVault<T> Vault<T>() => memory.Vault<T>();

    public IBranch Branch() => memory.Branch();
}
