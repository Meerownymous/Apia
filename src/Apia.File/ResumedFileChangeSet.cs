namespace Apia.File;

/// <summary>The given change set, whose interrupted publication is finished already.</summary>
public sealed class ResumedFileChangeSet(IFileChangeSet inner)
    : FileChangeSetEnvelope(inner.Stage, inner.Publish, inner.Discard, () => Task.CompletedTask, inner.LogState);
