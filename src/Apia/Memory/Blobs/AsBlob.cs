namespace Apia.Memory.Blobs;

/// <summary>Blob made of details and content.</summary>
public sealed class AsBlob<TDetails>(TDetails details, IContent content)
    : BlobEnvelope<TDetails>(() => details, content.Stream);
