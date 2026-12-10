using OneOf;

namespace Apia.File;

/// <summary>Changes to the files of one directory, staged to become visible all at once.</summary>
public interface IStagedFiles
{
    /// <summary>
    /// Stages these steps, in their order: entities to be saved or removed, files written for a target, to be moved
    /// over it, and bytes to be overwritten or files to be deleted once the readers they wait for have finished.
    /// </summary>
    void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps);

    /// <summary>
    /// Makes everything staged visible at once and durable on the disk, then overwrites and deletes what no reader
    /// waits on and records the rest, which a later publication clears.
    /// </summary>
    Task Publish();

    /// <summary>Deletes every staged file and leaves every target as it stands.</summary>
    Task Discard();

    /// <summary>Finishes the moves of a publication that was interrupted, or discards them where it was interrupted too early.</summary>
    Task Resume();

    /// <summary>The log of what is published and stands in no index yet, as it stands when the task completes.</summary>
    Task<LogState> LogState();
}
