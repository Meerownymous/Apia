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
/// A memory keeping its entities in process, configured by identities alone. Commits are atomic and run
/// one at a time; a read sees the state before or after a commit.
/// </summary>
public sealed class RamMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    public RamMemory(IIdentities identities, IOverrides overrides)
    {
        var stores = new RamStores(identities);
        var guard = new ProcessGuard(new SemaphoreSlim(1, 1));
        var queued = new QueuedStores(guard, stores);
        recall = new ComposedRecall(new StoreVaults(queued), overrides);
        branches = new StoreBranches(
            queued,
            identities,
            overrides,
            new QueuedCommitStep(guard, new StoreCommitStep(stores)));
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
