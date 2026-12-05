using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// A memory holding its entities in Postgres through Marten, its reading side and its write entry over
/// one document store. Moving to SQL is a change of composition and nothing else: the identities are
/// the same ones every other backend is composed from.
/// <para>
/// Marten decides for itself which member of an entity carries its id. The document store handed in
/// here must be configured so that it agrees with the identities — Apia does not configure Marten.
/// </para>
/// <para>
/// Commit atomicity: a commit is one serializable Marten transaction across every entity type it
/// touches, so it either happens entirely or not at all, and two commits competing for one entity end
/// as one committed and one stale. Reads through a branch stay outside that transaction.
/// </para>
/// <para>
/// Racing commits: the commits of this memory take the turn it is given, which is how many of them run
/// as transactions at once. A database refuses a transaction it cannot order against the ones beside
/// it, and asking for more transactions at once than the pool has connections turns that refusal into
/// a wait for a connection: give it a turn as wide as the pool, and narrower where commits of the same
/// entity type race — see
/// docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md.
/// </para>
/// </summary>
public sealed class PostgresMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IOverrides overrides, IGuard commits)
    {
        recall = new ComposedRecall(new PostgresVaults(store), overrides);
        branches = new PostgresBranches(store, identities, overrides, commits);
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
