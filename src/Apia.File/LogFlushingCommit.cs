using Apia.Memory.Branch.Commit;

namespace Apia.File;

/// <summary>The given commit, answered once the log holds its frame on the disk.</summary>
public sealed class LogFlushingCommit(ICommitLog log, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        var outcome = await inner.Write(staged);
        await outcome.Match(_ => log.Flush(), _ => Task.CompletedTask);
        return outcome;
    });
