using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>A refused answer: it is the refusal and leaves the branch uncommitted.</summary>
public sealed class RefusedAnswer<TOutcome>(TOutcome refusal) : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> other) => this;

    public Task<TOutcome> ThenCommit(IBranch branch, TOutcome success) => Task.FromResult(refusal);
}
