using OneOf;

namespace Apia.Blobs;

/// <summary>The raw data one branch staged for its blobs, each blob's latest standing, kept or removed once the branch's commit ends.</summary>
public interface IStagedContents
{
    /// <summary>
    /// The given raw data as the content of the blob of type T with the given id, written where no reader finds
    /// it until a commit writes that blob; it replaces what this branch staged for the blob before.
    /// </summary>
    Task<IContent> Content<T>(Guid blob, Stream raw);

    /// <summary>Where the raw data this branch last staged for the blob of type T with the given id lies, or <see cref="None"/> where it staged none.</summary>
    OneOf<Guid, None> Location<T>(Guid blob);

    /// <summary>Takes note of raw data a commit's write leaves unnamed, removed once that commit has gone through.</summary>
    void Release(Guid location);

    /// <summary>Removes what a commit that went through left unnamed: released raw data and staged raw data a later staging replaced.</summary>
    Task Keep();

    /// <summary>Removes every raw data this branch staged, for a commit that went stale or failed.</summary>
    Task Discard();
}
