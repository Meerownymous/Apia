namespace Apia.Memory.Blobs;

/// <summary>Raw data of any size, read as a stream.</summary>
public interface IContent
{
    /// <summary>Raw data from its first byte, as a stream that the caller has to dispose.</summary>
    Task<Stream> Stream();
}
