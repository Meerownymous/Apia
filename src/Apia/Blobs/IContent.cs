namespace Apia.Blobs;

/// <summary>The raw data of a blob, crossing into and out of a memory only as a stream.</summary>
public interface IContent
{
    /// <summary>The raw data from its first byte, as a stream the caller disposes.</summary>
    Task<Stream> Stream();
}
