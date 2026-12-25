namespace Apia.Memory.Blobs;

/// <summary>Place for raw data, each piece at its own location.</summary>
public interface IContents
{
    /// <summary>Writes the raw data chunk by chunk.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>Raw data at this location, as a seekable stream of known length that the caller disposes.</summary>
    Task<Stream> Stream(Guid location);

    /// <summary>Removes the raw data at these locations, skips empty ones.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
