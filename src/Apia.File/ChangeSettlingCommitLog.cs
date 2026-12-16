namespace Apia.File;

/// <summary>The given log, whose flush is followed by the removal of what its commits have replaced.</summary>
public sealed class ChangeSettlingCommitLog(IFileChangeSet changeSet, ICommitLog inner)
    : CommitLogEnvelope(
        inner,
        async () =>
        {
            await inner.Flush();
            // Published empty, the change set carries out what its earlier publications left waiting.
            await changeSet.Publish();
        }
    );
