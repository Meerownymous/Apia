using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>
/// Branches over the given stores, each writing through the given commit; the commits that ask their questions again
/// take turns of the guard.
/// </summary>
public sealed class StoreBranches(
    IStores stores,
    IIdentities identities,
    IGuard guard,
    ICommit commit
)
    : BranchesEnvelope(() =>
        new StoreBranch(stores, identities, guard, commit)
    )
{
    /// <summary>The branches with a guard of their own, one turn wide.</summary>
    public StoreBranches(IStores stores, IIdentities identities, ICommit commit)
        : this(
            stores,
            identities,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            commit
        )
    {
    }
}
