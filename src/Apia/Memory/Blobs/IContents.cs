namespace Apia.Memory.Blobs;

/// <summary>Place for raw data, where each piece has its own location.</summary>
public interface IContents
{
    /// <summary>Writes the raw data chunk by chunk.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>Raw data at this location, as a seekable stream of known length that the caller has to dispose.</summary>
    /// <remarks>A location without raw data throws <see cref="MissingRawDataException"/>.</remarks>
    Task<Stream> RawData(Guid location);

    /// <summary>Removes the raw data at these locations and skips empty ones.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
