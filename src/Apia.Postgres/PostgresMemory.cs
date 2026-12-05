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
/// A memory keeping its entities in Postgres through a Marten store whose id members agree with the
/// identities. It runs as many commits at once as the guard admits: best as wide as the connection
/// pool, narrower where commits of one entity type race. One entity type takes a specialised store at
/// composition, the seam that replaces it without touching a use case; the memory keeps one transaction
/// per commit, the session's, and every store writes through it.
/// </summary>
public sealed class PostgresMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits)
        : this(store, identities, warps, commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made in every session the memory opens and queueing its writes there, as Store, Delete and QueueSqlCommand do, so they go out with the commit.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresIn<IDocumentSession> stores)
    {
        recall = new ComposedRecall(new PostgresVaults(store, stores), warps);
        branches = new PostgresBranches(store, identities, warps, commits, stores);
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
