using OneOf;

namespace Apia.File;

/// <summary>Changes to the files of one directory, staged to become visible all at once.</summary>
public interface IFileChangeSet
{
    /// <summary>Stages these steps, in their order.</summary>
    void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps);

    /// <summary>Makes everything staged visible at once and durable on the disk.</summary>
    Task Publish();

    /// <summary>Deletes every staged file and leaves every target as it stands.</summary>
    Task Discard();

    /// <summary>Finishes a publication that was interrupted.</summary>
    Task Resume();

    /// <summary>The log of what is published, as it stands when the task completes.</summary>
    Task<LogState> LogState();
}
