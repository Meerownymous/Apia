using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>
/// A memorizing over the given stores, whose branches write through the commit; commits that ask again take turns.
/// </summary>
public sealed class StoreMemorizing(
    IStores stores,
    IIdentities identities,
    IGuard guard,
    ICommit commit,
    IEnumerable<Guid> revisionIds,
    IShownValues shownValues
)
    : MemorizingEnvelope(() =>
        new StoreBranch(stores, identities, guard, commit, revisionIds, shownValues)
    )
{
    /// <summary>The branches, each renewing the next revision in turn.</summary>
    public StoreMemorizing(IStores stores, IIdentities identities, IGuard guard, ICommit commit)
        : this(
            stores,
            identities,
            guard,
            commit,
            new RotatedRevisionIds(new RevisionIds()),
            new ReadableValues()
        )
    {
    }

    /// <summary>The branches with a guard of their own, one turn wide.</summary>
    public StoreMemorizing(IStores stores, IIdentities identities, ICommit commit)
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
