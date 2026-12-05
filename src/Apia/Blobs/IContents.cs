namespace Apia.Blobs;

/// <summary>
/// The raw data of a memory's blobs, each kept under a location of its own and moved in bounded chunks.
/// Raw data under a location no committed blob names is reached by nobody, which is what lets contents live
/// outside the memory's transaction, in an object store as well.
/// </summary>
public interface IContents
{
    /// <summary>Writes the given raw data under the given location, reading it in bounded chunks.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>The raw data under the given location from its first byte, as a stream the caller disposes.</summary>
    Task<Stream> Content(Guid location);

    /// <summary>Removes the raw data under each given location; a location holding nothing is passed over.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
