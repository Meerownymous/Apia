using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.File;

/// <summary>
/// A commit on disk whose entity types all become visible at once; an interrupted commit is finished or
/// discarded by the next one.
/// </summary>
public sealed class FileCommitStep(IPublication publication, ICommitStep inner) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await publication.Resume();
        try
        {
            var outcome = await inner.Outcome(staged);
            // A stale outcome stages nothing, so this publishes only a committed outcome's writes.
            await publication.Publish();
            return outcome;
        }
        catch
        {
            await publication.Discard();
            throw;
        }
    }
}
