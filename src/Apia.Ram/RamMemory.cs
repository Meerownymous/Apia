using Apia;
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
/// a time and a read sees the state before or after a commit.
/// </remarks>
public sealed class RamMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory over the given identities and warps.</summary>
    public RamMemory(IIdentities identities, IWarps warps)
    {
        var stores = new RamStores(identities);
        var guard = new ProcessGuard(new SemaphoreSlim(1, 1));
        var queued = new QueuedStores(guard, stores);
        recall = new ComposedRecall(new StoreVaults(queued), warps);
        branches = new StoreBranches(
            queued,
            identities,
            warps,
            new QueuedCommitStep(guard, new StoreCommitStep(stores, 1)));
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
