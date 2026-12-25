namespace Apia.Memory.Blobs;

/// <summary>The place where raw data is kept, each piece at a location of its own.</summary>
public interface IContents
{
    /// <summary>Writes the raw data to the given location, chunk by chunk, so it is never in RAM as a whole.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>
    /// The raw data at the given location, as a seekable stream of known length that the caller disposes.
    /// </summary>
    Task<Stream> Stream(Guid location);

    /// <summary>Removes the raw data at the given locations and skips those that hold nothing.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
