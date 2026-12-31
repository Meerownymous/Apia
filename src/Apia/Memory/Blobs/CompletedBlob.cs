namespace Apia.Memory.Blobs;

/// <summary>Blob whose parts have all arrived.</summary>
// Saving it makes the raw data readable, and throws InvalidOperationException if a part is missing.
public sealed class CompletedBlob<TDetails>(IBlob<TDetails> blob) : BlobEnvelope<TDetails>(blob);
