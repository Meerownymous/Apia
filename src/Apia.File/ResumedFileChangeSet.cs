namespace Apia.File;

/// <summary>The given change set, whose Resume completes at once.</summary>
public sealed class ResumedFileChangeSet(IFileChangeSet inner)
    : FileChangeSetEnvelope(inner.Stage, inner.Publish, inner.Discard, () => Task.CompletedTask, inner.LogState);
