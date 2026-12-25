namespace Apia.File;

/// <summary>Change set whose interrupted publication is already finished.</summary>
public sealed class ResumedFileChangeSet(IFileChangeSet inner)
    : FileChangeSetEnvelope(inner.Stage, inner.Publish, inner.Discard, () => Task.CompletedTask, inner.LogState);
