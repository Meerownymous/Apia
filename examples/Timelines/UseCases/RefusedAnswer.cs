using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>A refused answer: it is the refusal and leaves the branch as it was.</summary>
public sealed class RefusedAnswer<TSuccess, TOutcome>(TOutcome refusal) : IAnswer<TSuccess, TOutcome>
{
    public IAnswer<TSuccess, TOutcome> Require(bool holds, Func<TOutcome> other) => this;

    public Task<TOutcome> ThenSave(IBranch branch, TSuccess entity) => Task.FromResult(refusal);

    public Task<TOutcome> ThenCommit(IBranch branch, TSuccess success) => Task.FromResult(refusal);
}
