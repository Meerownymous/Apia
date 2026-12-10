using OneOf;

namespace Apia.File;

/// <summary>A log of changes to entities, one frame for each commit; a frame counts once it stands whole.</summary>
public interface ICommitLog
{
    /// <summary>
    /// The log as its whole frames stand when the task completes, read on from where the last answer
    /// stopped; a frame cut short counts for nothing.
    /// </summary>
    Task<LogState> State();

    /// <summary>
    /// Appends one frame holding these changes and the lines of the steps they leave waiting, behind the last
    /// whole frame of the given state, and flushes it to the disk; bytes of a frame cut short behind that state
    /// are cut off first. A frame that does not reach the disk whole is cut off again before this throws.
    /// </summary>
    Task Append(
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    );

    /// <summary>
    /// The empty log of the next generation, starting at this sequence, written and flushed beside its target and
    /// left pending.
    /// </summary>
    Task<PendingMove> Successor(LogState basis, long sequence);
}
