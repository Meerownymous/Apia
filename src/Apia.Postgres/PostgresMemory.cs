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
/// committed state and run outside the guard. A blob's raw data lies in <c>apia_contents</c> of the store's
/// schema, written outside the commit's transaction and reached once the commit goes through.
/// </remarks>
public sealed class PostgresMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory over the given document store, keeping no blobs.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits)
        : this(store, identities, warps, new EmptyBlobs(), commits)
    {
    }

    /// <summary>A memory over the given document store, keeping blobs of the given blob types.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IBlobs blobs, IGuard commits)
    {
        var contents = new PostgresContents(store);
        recall = new ComposedRecall(new BlobVaults(blobs, contents, new PostgresVaults(store)), warps);
        branches = new PostgresBranches(
            store,
            new BlobIdentities(blobs, identities),
            warps,
            blobs,
            contents,
            commits);
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
