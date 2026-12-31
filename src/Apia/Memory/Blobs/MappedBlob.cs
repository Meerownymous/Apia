namespace Apia.Memory.Blobs;

/// <summary>Blob with its details mapped by the function.</summary>
public sealed class MappedBlob<TDetails, TMapped>(IBlob<TDetails> blob, Func<TDetails, TMapped> detailsAsMapped)
    : BlobEnvelope<TMapped>(() => detailsAsMapped(blob.Details()), blob.Stream);
