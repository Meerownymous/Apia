using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>The answer a writing use case ends in: what it requires first, then the commit.</summary>
public interface IAnswer<TOutcome>
{
    /// <summary>The answer that is the refusal where the requirement fails; the first requirement that fails wins.</summary>
    IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal);

    /// <summary>The refusal of a failed requirement, or else the success once the branch is committed, or the outcome of a stale commit.</summary>
    Task<TOutcome> ThenCommit(IBranch branch, TOutcome success);
}
