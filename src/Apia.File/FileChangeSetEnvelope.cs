using OneOf;

namespace Apia.File;

/// <summary>File change set made of functions.</summary>
public abstract class FileChangeSetEnvelope(
    Action<IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> stage,
    Func<Task> publish,
    Func<Task> discard,
    Func<Task> resume,
    Func<Task<LogState>> logState
)
    : IFileChangeSet
{
    /// <summary>File change set that behaves like the given one.</summary>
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
