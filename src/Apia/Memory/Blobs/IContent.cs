namespace Apia.Memory.Blobs;

/// <summary>Raw data of any size.</summary>
public interface IContent
{
    /// <summary>Raw data to read, as a stream that the caller has to dispose.</summary>
    Task<Stream> RawData();

    /// <summary>Writes the raw data to the contents at the location.</summary>
    Task WriteTo(IContents contents, Guid location);
}
