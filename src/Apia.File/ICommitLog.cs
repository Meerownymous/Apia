using OneOf;

namespace Apia.File;

/// <summary>A log of changes to entities, with one frame for each commit.</summary>
// A frame counts only once it is complete.
public interface ICommitLog
{
    /// <summary>The state of the log, up to its last complete frame.</summary>
    Task<LogState> State();

    /// <summary>Appends one frame with these changes after the given state.</summary>
    // It is on the disk only after a flush.
    Task Append(
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    );

    /// <summary>Flushes all appended frames to the disk.</summary>
    Task Flush();

    /// <summary>
    /// The empty log of the next generation, written to a pending file that still has to be moved into place.
    /// </summary>
    Task<PendingMove> Successor(LogState basis, long sequence);
}
