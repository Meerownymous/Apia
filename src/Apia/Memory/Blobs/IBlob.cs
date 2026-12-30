namespace Apia.Memory.Blobs;

/// <summary>Raw data of any size, with details about it.</summary>
public interface IBlob<TDetails>
{
    /// <summary>Details about the raw data.</summary>
    TDetails Details();

    /// <summary>Raw data from its first byte, as a stream that the caller has to dispose.</summary>
    Task<Stream> Stream();
}
