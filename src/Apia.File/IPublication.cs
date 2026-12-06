using OneOf;

namespace Apia.File;

/// <summary>
/// What a commit changes in one directory, made visible all at once, and the bytes and files it ends, cleared
/// once no reader needs them.
/// </summary>
public interface IPublication
{
    /// <summary>
    /// Takes these steps, in their order: entities to be saved or removed when the publication goes out, files
    /// written for a target, to be moved over it then, and bytes to be overwritten or files to be deleted once
    /// the readers they wait for have finished.
    /// </summary>
    void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>> steps);

    /// <summary>
    /// Makes everything staged visible at once and durable on the disk, then overwrites and deletes what no
    /// reader waits on, this publication's and what earlier ones kept, and keeps the rest, recorded, for a
    /// later publication to finish; the next run finishes or discards an interrupted publication.
    /// </summary>
    Task Publish();

    /// <summary>Deletes every staged file and leaves every target as it stands; a failed commit calls it.</summary>
    Task Discard();

    /// <summary>
    /// Finishes the moves of a publication an earlier run left incomplete, while readers wait; every read and
    /// commit calls it first.
    /// </summary>
    Task Resume();

    /// <summary>
    /// The changes published since the indexes of the directory's entity types were last written, as they stand
    /// when the task completes; a read takes them together with the indexes.
    /// </summary>
    Task<LogState> Logged();
}
