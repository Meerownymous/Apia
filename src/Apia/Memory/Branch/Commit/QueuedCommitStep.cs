using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step the commits of one memory take in turn. The turn is held across the comparison and
/// the write alike, which is what leaves no instant for another commit to pass through, and what makes
/// a commit touching several entity types indivisible as well. Reads of the same memory take the turn
/// too, so none of them falls between the writes of one commit.
/// </summary>
public sealed class QueuedCommitStep(IGuard guard, ICommitStep inner) : ICommitStep
{
    public Task<OneOf<Committed, Stale>> Outcome(IStagings staged) => guard.Outcome(() => inner.Outcome(staged));
}
