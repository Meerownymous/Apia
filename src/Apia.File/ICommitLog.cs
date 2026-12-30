using OneOf;

namespace Apia.File;

/// <summary>Log of changes to entities, with one frame for each commit.</summary>
// A frame counts only once it is complete.
public interface ICommitLog
{
    /// <summary>State of the log up to its last complete frame.</summary>
    Task<LogState> State();

    /// <summary>Adds a frame with these changes after the given state.</summary>
    // It is only on the disk after a flush.
    Task Append(
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    );

    /// <summary>Writes all appended frames to the disk.</summary>
    Task Flush();

    /// <summary>Empty log for the next generation, in a pending file that still has to be moved into place.</summary>
    Task<PendingMove> Successor(LogState basis, long sequence);
}
