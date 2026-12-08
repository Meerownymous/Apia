using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// A commit in process whose stores hold their writes back, and which writes all of them once every store
/// has taken its share and the outcome is Committed; a store that throws while taking it leaves every store as
/// it stood, and a held-back writing writes without failing. The memory's commits take turns, so one collection
/// of held-back writings serves all of them.
/// </summary>
public sealed class RamCommitStep(ICollection<IWriting> held, ICommitStep inner) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        try
        {
            var outcome = await inner.Outcome(staged);
            // The finally drops whatever a stale outcome held back.
            await outcome.Match(_ =>
                new ResolvedBranchChanges(held.ToList())
                    .Write(), _ => Task.CompletedTask
            );
            return outcome;
        }
        finally
        {
            held.Clear();
        }
    }
}
