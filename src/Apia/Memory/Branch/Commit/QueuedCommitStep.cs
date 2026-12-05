using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit step whose commits take turns, as many at once as the guard allows.</summary>
public sealed class QueuedCommitStep(IGuard guard, ICommitStep inner) : ICommitStep
{
    public Task<OneOf<Committed, Stale>> Outcome(IStagings staged) => guard.Outcome(() => inner.Outcome(staged));
}
