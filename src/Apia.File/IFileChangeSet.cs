using OneOf;

namespace Apia.File;

/// <summary>Changes to the files of one directory, staged to become visible all at once.</summary>
public interface IFileChangeSet
{
    /// <summary>Stages these steps, in their order.</summary>
    void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps);

    /// <summary>Makes all staged changes visible at once.</summary>
    // They are on the disk only after the log is flushed.
    Task Publish();

    /// <summary>Deletes the files of the change set and leaves every other file as it is.</summary>
    Task Discard();

    /// <summary>Finishes a publication that was interrupted.</summary>
    Task Resume();

    /// <summary>The state of the log with everything that is published.</summary>
    Task<LogState> LogState();
}
