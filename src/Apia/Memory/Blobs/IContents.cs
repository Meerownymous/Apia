namespace Apia.Memory.Blobs;

/// <summary>Raw data, each kept under a location of its own and moved in bounded chunks.</summary>
public interface IContents
{
    /// <summary>Writes the given raw data under the given location, reading it in bounded chunks.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>The raw data under the given location from its first byte, as a stream the caller disposes, which states its length and seeks to any offset.</summary>
    Task<Stream> Stream(Guid location);

    /// <summary>Removes the raw data under each given location; a location holding nothing is passed over.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
