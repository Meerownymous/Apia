using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// A commit in process whose stores hold their writes back, and which writes all of them once every store
/// has taken its share; a store that throws while taking it leaves every store as it stood, and a held-back
/// writing writes without failing. The memory's commits take turns,
/// so one collection of held-back writings serves all of them.
/// </summary>
public sealed class RamCommitStep(ICollection<IWriting> held, ICommitStep inner) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        try
        {
            var outcome = await inner.Outcome(staged);
            // A stale outcome holds nothing back, so this writes only a committed outcome's writings.
            await new ResolvedBranchChanges(held.ToList()).Write();
            return outcome;
        }
        finally
        {
            held.Clear();
        }
    }
}
