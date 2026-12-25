using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.File;

/// <summary>The given commit, which publishes its change set if it is Committed and discards it otherwise.</summary>
public sealed class FilePublishingCommit(IFileChangeSet changeSet, ICommit inner)
    : CommitEnvelope(async stagings =>
    {
        await changeSet.Resume();
        try
        {
            var outcome = await inner.Write(stagings);
            await outcome.Match(_ => changeSet.Publish(), _ => changeSet.Discard());
            return outcome;
        }
        catch
        {
            await changeSet.Discard();
            throw;
        }
    });
