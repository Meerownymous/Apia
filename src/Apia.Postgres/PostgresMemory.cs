using Apia;
using Apia.Blobs;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// A memory keeping its entities in Postgres through a Marten store, for production and several instances over
/// one database.
/// </summary>
/// <remarks>
/// Configure the store so that its id members agree with the identities. The guard sets how many commits run at
/// once: as wide as the connection pool carries, narrower where commits of one entity type race. Reads see
/// committed state and run outside the guard. One entity type takes a specialised store at composition, the
/// seam that replaces it without touching a use case; the memory keeps one transaction per commit, the
/// session's, and every store writes through it. A blob's raw data lies in <c>apia_contents</c> of the store's
/// schema, written outside the commit's transaction and reached once the commit goes through.
/// </remarks>
public sealed class PostgresMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it, keeping no blobs.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits)
        : this(store, identities, warps, new EmptyBlobs(), commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made in every session the memory opens and queueing its writes there, as Store, Delete and QueueSqlCommand do, so they go out with the commit.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresIn<IDocumentSession> stores)
        : this(store, identities, warps, new EmptyBlobs(), commits, stores)
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it, keeping blobs of the given blob types.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IBlobs blobs, IGuard commits)
        : this(store, identities, warps, blobs, commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory keeping blobs of the given blob types, in which the given types keep a specialised store made in every session the memory opens.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IGuard commits,
        IStoresIn<IDocumentSession> stores)
    {
        var contents = new PostgresContents(store);
        var identified = new BlobIdentities(blobs, identities);
        recall = new ComposedRecall(
            new BlobVaults(blobs, contents, new PostgresVaults(store, identified, stores)),
            warps);
        branches = new PostgresBranches(
            store,
            identified,
            warps,
            blobs,
            contents,
            commits,
            stores);
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
