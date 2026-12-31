namespace Apia.Memory.Blobs;

/// <summary>Raw data that arrives in parts.</summary>
public interface IUpload
{
    /// <summary>Begins to accept parts.</summary>
    Task Begin();

    /// <summary>Writes the part with this number, counted from zero.</summary>
    // A part that has arrived is replaced.
    Task WritePart(int part, Stream raw);

    /// <summary>Parts that have arrived, in any order.</summary>
    IAsyncEnumerable<ArrivedPart> ArrivedParts();

    /// <summary>Makes the raw data readable and accepts no more parts.</summary>
    // It may be called again.
    Task Complete();
}
