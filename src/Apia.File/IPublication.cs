namespace Apia.File;

/// <summary>
/// The files a commit has written beside the ones they replace, published together. Every entity type a
/// commit touches is written to a file of its own first and none of them replaces anything, so that one
/// commit is one publication: either every type it touched is visible or none is.
/// </summary>
public interface IPublication
{
    /// <summary>Takes a file written for a target, to be moved over it when the publication goes out.</summary>
    void Stage(PendingMove move);

    /// <summary>
    /// Moves every staged file over its target. The moves are recorded on disk before the first of them,
    /// so a publication interrupted part-way is finished by the next publication of that directory.
    /// </summary>
    Task Publish();

    /// <summary>Deletes every staged file, replacing nothing.</summary>
    Task Discard();

    /// <summary>Finishes a publication an earlier run recorded and did not complete.</summary>
    Task Resume();

    /// <summary>
    /// Whether a publication stands recorded and unfinished. Asked before resuming, so that the turn
    /// finishing one needs is taken where there is one to finish.
    /// </summary>
    bool Unfinished();
}
