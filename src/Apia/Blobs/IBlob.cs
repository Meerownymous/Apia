namespace Apia.Blobs;

/// <summary>An entity of opaque raw data of any size, streamed in and out, with the details a use case keeps about it.</summary>
public interface IBlob<TDetails>
{
    /// <summary>The id the blob is stored under.</summary>
    Guid Id();

    /// <summary>What a use case keeps about the raw data.</summary>
    TDetails Details();

    /// <summary>The raw data from its first byte, as a fresh stream the caller disposes.</summary>
    Task<Stream> Stream();
}
