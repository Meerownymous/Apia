using Apia;
using Apia.Blobs;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Ram;

/// <summary>
/// A memory in process for tests, prototypes and single-process state: a use case sees the behaviour it later
/// gets on disk or in a database.
/// </summary>
/// <remarks>
/// Entities stay in memory as the instances saved, so give the use case immutable entities. Commits run one at
/// a time and a read sees the state before or after a commit. Name the blob types it keeps through the
/// constructor that takes <see cref="IBlobs"/>.
/// </remarks>
public sealed class RamMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory over the given identities and warps, keeping no blobs.</summary>
    public RamMemory(IIdentities identities, IWarps warps) : this(identities, warps, new EmptyBlobs())
    {
    }

    /// <summary>A memory over the given identities and warps, keeping blobs of the given blob types.</summary>
    public RamMemory(IIdentities identities, IWarps warps, IBlobs blobs)
    {
        var identified = new BlobIdentities(blobs, identities);
        var stores = new RamStores(identified);
        var contents = new RamContents();
        var guard = new ProcessGuard(new SemaphoreSlim(1, 1));
        var queued = new QueuedStores(guard, stores);
        recall = new ComposedRecall(new BlobVaults(blobs, contents, new StoreVaults(queued)), warps);
        branches = new StoreBranches(
            queued,
            identified,
            warps,
            blobs,
            contents,
            new QueuedCommitStep(guard, new StoreCommitStep(stores)));
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
