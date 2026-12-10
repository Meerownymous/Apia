using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given commit, publishing the staged files where it is Committed and discarding them where it is Stale or
/// throws; a publication that was interrupted is finished first.
/// </summary>
public sealed class FilePublishingCommit(IStagedFiles staged, ICommit inner)
    : CommitEnvelope(async stagings =>
    {
        await staged.Resume();
        try
        {
            var outcome = await inner.Outcome(stagings);
            await outcome.Match(_ => staged.Publish(), _ => staged.Discard());
            return outcome;
        }
        catch
        {
            await staged.Discard();
            throw;
        }
    });
