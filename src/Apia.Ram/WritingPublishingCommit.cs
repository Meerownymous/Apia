using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// The given commit, publishing the given change set where it is Committed and discarding it where it is Stale or
/// throws.
/// </summary>
public sealed class WritingPublishingCommit(IWritingChangeSet changeSet, ICommit inner)
    : CommitEnvelope(async stagings =>
    {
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
