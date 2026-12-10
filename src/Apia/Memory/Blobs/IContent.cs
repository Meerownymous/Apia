namespace Apia.Memory.Blobs;

/// <summary>Raw data of any size, handed out as a stream.</summary>
public interface IContent
{
    /// <summary>The raw data from its first byte, as a stream the caller disposes.</summary>
    Task<Stream> Stream();
}
