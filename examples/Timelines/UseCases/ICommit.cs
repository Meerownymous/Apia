using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>The commit a writing use case ends with, answering in the outcomes of that use case.</summary>
public interface ICommit<TOutcome>
{
    /// <summary>The given answer once the branch is committed, or the outcome of a stale commit.</summary>
    Task<TOutcome> Of(IBranch branch, TOutcome answer);
}
