namespace Apia.Memory.Blobs;

/// <summary>One piece of raw data, from this byte on, with the size of the whole.</summary>
/// <remarks>Save every piece of a blob with the same details and the same size.</remarks>
public sealed class PartialContent(Stream raw, long from, long blobSizeBytes)
    : ContentEnvelope(() => Task.FromResult<Stream>(new PartialStream(raw, from, blobSizeBytes)));
