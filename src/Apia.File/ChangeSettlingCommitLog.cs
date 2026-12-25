namespace Apia.File;

/// <summary>The given log, whose flush also removes the bytes that its commits have replaced.</summary>
public sealed class ChangeSettlingCommitLog(IFileChangeSet changeSet, ICommitLog inner)
    : CommitLogEnvelope(
        inner,
        async () =>
        {
            await inner.Flush();
            // Publishing an empty change set carries out what earlier publications left waiting.
            await changeSet.Publish();
        }
    );
