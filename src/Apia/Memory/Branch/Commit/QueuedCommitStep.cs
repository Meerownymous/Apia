using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step the commits of one memory take in turn, the turn held across comparison and write; the guard
/// sets how many commits run at once.
/// </summary>
public sealed class QueuedCommitStep(IGuard guard, ICommitStep inner) : ICommitStep
{
    public Task<OneOf<Committed, Stale>> Outcome(IStagings staged) => guard.Outcome(() => inner.Outcome(staged));
}
