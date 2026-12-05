using OneOf;

namespace Apia.File;

/// <summary>The files a commit has written, made visible all at once.</summary>
public interface IPublication
{
    /// <summary>
    /// Takes a file written for a target, to be moved over it when the publication goes out, or bytes to be
    /// overwritten once every move is done.
    /// </summary>
    void Stage(OneOf<PendingMove, Erasure> step);

    /// <summary>
    /// Moves every staged file over its target, then overwrites every staged erasure; the next run finishes or
    /// discards an interrupted publication.
    /// </summary>
    Task Publish();

    /// <summary>Deletes every staged file and leaves every target as it stands; a failed commit calls it.</summary>
    Task Discard();

    /// <summary>Finishes a publication an earlier run left incomplete; every read and commit calls it first.</summary>
    Task Resume();

    /// <summary>Whether an earlier publication stands unfinished.</summary>
    bool Unfinished();
}
