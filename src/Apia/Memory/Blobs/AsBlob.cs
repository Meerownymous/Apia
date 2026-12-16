namespace Apia.Memory.Blobs;

/// <summary>A blob of the given details and content.</summary>
public sealed class AsBlob<TDetails>(TDetails details, IContent content)
    : BlobEnvelope<TDetails>(() => details, content.Stream);
