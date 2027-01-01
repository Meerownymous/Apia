namespace Apia.Memory.Blobs;

/// <summary>Content that throws InvalidOperationException, because a piece of the raw data is missing.</summary>
public sealed class MissingContent(Guid blobId)
    : ContentEnvelope(() =>
        throw new InvalidOperationException($"The raw data of the blob {blobId} is not all there yet. Save its missing pieces first.")
    );
