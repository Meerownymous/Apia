namespace Apia.Memory.Blobs;

/// <summary>Raw data, each kept under a location of its own and moved in bounded chunks.</summary>
public interface IContents
{
    /// <summary>Writes the given raw data under the location, reading it in bounded chunks.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>
    /// The raw data under the given location, as a seekable stream of known length that the caller disposes.
    /// </summary>
    Task<Stream> Stream(Guid location);

    /// <summary>Removes the raw data under each given location; a location holding nothing is passed over.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
