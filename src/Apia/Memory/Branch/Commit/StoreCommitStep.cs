using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step over the given stores, which stage the writing and answer the reads in one step; backends
/// decorate it with their turn and publish the writing of a Committed outcome only.
/// </summary>
public sealed class StoreCommitStep(IStores stores) : ICommitStep
{
    public Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
        => new StagedBranchChanges(staged.Changes(stores)).Outcome();
}
