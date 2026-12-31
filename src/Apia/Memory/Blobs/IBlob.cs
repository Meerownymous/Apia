namespace Apia.Memory.Blobs;

/// <summary>Raw data of any size, with details about it.</summary>
public interface IBlob<TDetails>
{
    /// <summary>Details about the raw data.</summary>
    TDetails Details();

    /// <summary>Raw data from its first byte, as a stream that the caller has to dispose.</summary>
    // Throws InvalidOperationException until the raw data is complete.
    Task<Stream> Stream();

    /// <summary>Writes the part of an open upload with this number, counted from zero.</summary>
    // A part that has arrived is replaced. A part of a wrong size throws InvalidOperationException.
    Task WritePart(int part, Stream raw);

    /// <summary>Numbers of the arrived parts of an open upload, in any order.</summary>
    IAsyncEnumerable<int> ArrivedParts();

    /// <summary>Location of the parts while an upload is open, and of the raw data otherwise.</summary>
    Task<Guid> Location();
}
