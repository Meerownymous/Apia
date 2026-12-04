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
/// A memory holding its entities in process, its reading side and its write entry over one set of
/// stores. Costs nothing to stand up: the identities of the stored types are the whole configuration.
/// A commit is all or nothing — every staged change is resolved before any store is written, and
/// applying resolved changes in process cannot fail.
/// <para>
/// Racing commits: the commits of one memory take their turn, and a commit holds its turn across both
/// the comparison of what its branch read and the write, so two commits competing for one entity end
/// as one committed and one stale.
/// </para>
/// <para>
/// Reads take that same turn, so a read waits for a running commit and sees every entity type as it
/// stood before the commit or as it stands after, never one type changed and another not.
/// </para>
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
