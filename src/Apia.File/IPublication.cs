using OneOf;

namespace Apia.File;

/// <summary>
/// The files a commit has written, made visible all at once, and the bytes and files it ends, cleared once no
/// reader needs them.
/// </summary>
public interface IPublication
{
    /// <summary>
    /// Takes a file written for a target, to be moved over it when the publication goes out, bytes to be
    /// overwritten or a file to be deleted once the readers they wait for have finished.
    /// </summary>
    void Stage(OneOf<PendingMove, Erasure, Leftover> step);

    /// <summary>
    /// Moves every staged file over its target while readers wait, then overwrites and deletes what no reader
    /// waits on, this publication's and what earlier ones kept, and keeps the rest, recorded, for a later
    /// publication to finish; the next run finishes or discards an interrupted publication.
    /// </summary>
    Task Publish();

    /// <summary>Deletes every staged file and leaves every target as it stands; a failed commit calls it.</summary>
    Task Discard();

    /// <summary>
    /// Finishes the moves of a publication an earlier run left incomplete, while readers wait; every read and
    /// commit calls it first.
    /// </summary>
    Task Resume();

    /// <summary>Whether the moves of an earlier publication stand unfinished.</summary>
    bool Unfinished();
}
