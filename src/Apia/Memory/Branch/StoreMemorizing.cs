using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Memorizing of stores.</summary>
// A commit that asks its questions again waits for its turn at the guard.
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
    /// <summary>Branches take the revisions in turn.</summary>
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

    /// <summary>One commit at a time asks its questions again.</summary>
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
