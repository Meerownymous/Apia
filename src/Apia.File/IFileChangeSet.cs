using OneOf;

namespace Apia.File;

/// <summary>Changes to the files of one directory, staged so they all become visible at once.</summary>
public interface IFileChangeSet
{
    /// <summary>Stages the steps in the given order.</summary>
    void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps);

    /// <summary>Makes all staged changes visible at once.</summary>
    // They are only on the disk after the log is flushed.
    Task Publish();

    /// <summary>Deletes the files of the change set.</summary>
    Task Discard();

    /// <summary>Finishes a publication that was interrupted.</summary>
    Task Resume();

    /// <summary>State of the log, including everything published.</summary>
    Task<LogState> LogState();
}
