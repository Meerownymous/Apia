using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.File;

/// <summary>Commit that publishes its change set if the outcome is Committed, and discards it otherwise.</summary>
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
