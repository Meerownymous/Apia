using OneOf;

namespace Apia.File;

/// <summary>A log of changes to entities, one frame for each commit; a frame counts once it is whole.</summary>
public interface ICommitLog
{
    /// <summary>The log as far as its frames are whole when the task completes.</summary>
    Task<LogState> State();

    /// <summary>
    /// Appends one frame with these changes behind the given state; it stands on the disk once the log is flushed.
    /// </summary>
    Task Append(
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    );

    /// <summary>Flushes every frame appended so far to the disk.</summary>
    Task Flush();

    /// <summary>
    /// The empty log of the next generation, starting at this sequence, written beside its target and left pending.
    /// </summary>
    Task<PendingMove> Successor(LogState basis, long sequence);
}
