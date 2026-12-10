using OneOf;

namespace Apia.File;

/// <summary>A file change set that answers as the one given.</summary>
public abstract class FileChangeSetEnvelope(IFileChangeSet inner) : IFileChangeSet
{
    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps) => inner.Stage(steps);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();

    public Task Resume() => inner.Resume();

    public Task<LogState> LogState() => inner.LogState();
}
