namespace Apia.File;

/// <summary>Commit log whose flush also removes the bytes that its commits have replaced.</summary>
public sealed class ChangeSettlingCommitLog(IFileChangeSet changeSet, ICommitLog inner)
    : CommitLogEnvelope(
        inner,
        async () =>
        {
            await inner.Flush();
            await changeSet.Publish();
        }
    );
