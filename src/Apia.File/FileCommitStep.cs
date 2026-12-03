using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.File;

/// <summary>
/// The one step of a commit on disk. The comparison and the write happen inside it, and what the write
/// produced is published only once every entity type the commit touched has been written, so a commit
/// that fails on a later type makes none of the earlier ones visible.
/// </summary>
public sealed class FileCommitStep(IPublication publication, ICommitStep inner) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await publication.Resume();
        try
        {
            var outcome = await inner.Outcome(staged);
            // A stale outcome writes nothing, so there is nothing staged for this to publish.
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
