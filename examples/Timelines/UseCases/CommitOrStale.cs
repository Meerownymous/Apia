using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;

namespace Timelines.UseCases;

/// <summary>A commit that answers a stale branch with the outcome the given function makes of it.</summary>
public sealed class CommitOrStale<TOutcome>(Func<Stale, TOutcome> refused) : ICommit<TOutcome>
{
    public async Task<TOutcome> Of(IBranch branch, TOutcome answer) => await
        branch.Commit()
            .Match(_ => answer, refused);
}
