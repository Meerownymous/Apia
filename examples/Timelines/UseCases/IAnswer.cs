using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>The answer a writing use case ends in: what it requires first, then the write.</summary>
public interface IAnswer<TSuccess, TOutcome>
{
    /// <summary>The answer that is the refusal where the requirement fails; the first requirement that fails wins.</summary>
    IAnswer<TSuccess, TOutcome> Require(bool holds, Func<TOutcome> refusal);

    /// <summary>Saves the entity, commits the branch and answers with the entity, unless refused or stale.</summary>
    Task<TOutcome> ThenSave(IBranch branch, TSuccess entity);

    /// <summary>Commits the branch and answers with the success, unless refused or stale.</summary>
    Task<TOutcome> ThenCommit(IBranch branch, TSuccess success);
}
