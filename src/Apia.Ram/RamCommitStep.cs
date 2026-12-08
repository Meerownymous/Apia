using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// A commit in process whose stores hold their writes back, and which writes all of them once every store
/// has taken its share and the outcome is Committed; a store that throws while taking it leaves every store as
/// it stood, and a held-back writing writes without failing.
/// </summary>
public sealed class RamCommitStep(IStagedWritings writings, ICommitStep inner)
    : CommitStepEnvelope(async stagings =>
    {
        try
        {
            var outcome = await inner.Outcome(stagings);
            // Only a committed outcome's writings are written; a stale outcome's are dropped.
            await outcome.Match(_ => writings.Publish(), _ => writings.Discard());
            return outcome;
        }
        catch
        {
            await writings.Discard();
            throw;
        }
    });
