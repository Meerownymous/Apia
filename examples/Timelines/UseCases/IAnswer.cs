using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>The answer a writing use case ends in: its refusals first, then the commit.</summary>
public interface IAnswer<TOutcome>
{
    /// <summary>The answer that is the refusal where it applies; the first refusal that applies wins.</summary>
    IAnswer<TOutcome> When(bool applies, Func<TOutcome> refusal);

    /// <summary>The refusal that applies, or else the success once the branch is committed, or the outcome of a stale commit.</summary>
    Task<TOutcome> ElseCommit(IBranch branch, TOutcome success);
}
