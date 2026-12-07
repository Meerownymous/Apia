using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;

namespace Timelines.UseCases;

/// <summary>An answer nothing has refused yet; a stale branch is answered with the outcome the given function makes of it.</summary>
public sealed class OpenAnswer<TOutcome>(Func<Stale, TOutcome> stale) : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) =>
        holds
            ? this
            : new RefusedAnswer<TOutcome>(
                refusal()
            );

    public async Task<TOutcome> ThenCommit(IBranch branch, TOutcome success) => await
        branch.Commit()
            .Match(_ => success, stale);
}
