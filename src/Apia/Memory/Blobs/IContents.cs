namespace Apia.Memory.Blobs;

/// <summary>Place for raw data, where each piece has its own location.</summary>
public interface IContents
{
    /// <summary>Writes the raw data chunk by chunk.</summary>
    Task Write(Guid location, Stream raw);

    /// <summary>Raw data at this location, as a seekable stream of known length that the caller has to dispose.</summary>
    Task<Stream> Stream(Guid location);

    /// <summary>Upload of raw data of this size to this location.</summary>
    // Streaming the location throws InvalidOperationException until the upload is complete.
    IUpload Upload(Guid location, AwaitedSize size);

    /// <summary>Removes the raw data and the uploads at these locations and skips empty ones.</summary>
    Task Remove(IReadOnlyCollection<Guid> locations);
}
