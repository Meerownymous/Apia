using Apia.Memory.Branch.Commit;

namespace Apia.File;

/// <summary>The given commit, which gives its outcome once the log is flushed to the disk.</summary>
public sealed class LogFlushingCommit(ICommitLog log, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        var outcome = await inner.Write(staged);
        await outcome.Match(_ => log.Flush(), _ => Task.CompletedTask);
        return outcome;
    });
