using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// A commit in process whose stores hold their writes back, and which writes all of them once every store
/// has taken its share; a store that throws leaves every store as it stood.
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
