using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;

namespace Timelines.UseCases;

/// <summary>An answer nothing has refused yet, worded by the two functions given: one for success, one for a stale branch.</summary>
public sealed class OpenAnswer<TSuccess, TOutcome>(Func<TSuccess, TOutcome> done, Func<Stale, TOutcome> stale)
    : IAnswer<TSuccess, TOutcome>
{
    public IAnswer<TSuccess, TOutcome> Require(bool holds, Func<TOutcome> refusal) =>
        holds
            ? this
            : new RefusedAnswer<TSuccess, TOutcome>(
                refusal()
            );

    public async Task<TOutcome> ThenSave(IBranch branch, TSuccess entity)
    {
        await branch.Save(entity);
        return await ThenCommit(branch, entity);
    }

    public async Task<TOutcome> ThenCommit(IBranch branch, TSuccess success) => await
        branch.Commit()
            .Match(
                _ => done(success),
                stale
            );
}
