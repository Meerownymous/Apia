using OneOf;

namespace Apia.File;

/// <summary>A file change set that answers as the given functions do.</summary>
public abstract class FileChangeSetEnvelope(
    Action<IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> stage,
    Func<Task> publish,
    Func<Task> discard,
    Func<Task> resume,
    Func<Task<LogState>> logState
)
    : IFileChangeSet
{
    /// <summary>The file change set that answers as the one given.</summary>
    public FileChangeSetEnvelope(IFileChangeSet inner)
        : this(inner.Stage, inner.Publish, inner.Discard, inner.Resume, inner.LogState)
    {
    }

    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps) => stage(steps);

    public Task Publish() => publish();

    public Task Discard() => discard();

    public Task Resume() => resume();

    public Task<LogState> LogState() => logState();
}
