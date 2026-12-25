using Apia.Memory.Branch.Commit;

namespace Apia.File;

/// <summary>Commit that flushes the log to the disk before it reports Committed.</summary>
public sealed class LogFlushingCommit(ICommitLog log, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        var outcome = await inner.Write(staged);
        await outcome.Match(_ => log.Flush(), _ => Task.CompletedTask);
        return outcome;
    });
