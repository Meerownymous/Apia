using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.File;

/// <summary>
/// A commit on disk whose entity types all become visible at once; an interrupted commit is finished or
/// discarded by the next one.
/// </summary>
public sealed class FileCommitStep(IStagedFiles staged, ICommitStep inner)
    : CommitStepEnvelope(async stagings =>
    {
        await staged.Resume();
        try
        {
            var outcome = await inner.Outcome(stagings);
            // Only a committed outcome's files go out; a stale outcome's staged files are discarded.
            await outcome.Match(_ => staged.Publish(), _ => staged.Discard());
            return outcome;
        }
        catch
        {
            await staged.Discard();
            throw;
        }
    });
