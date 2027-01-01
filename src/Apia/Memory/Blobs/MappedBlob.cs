namespace Apia.Memory.Blobs;

/// <summary>Blob with its details mapped by the function.</summary>
public sealed class MappedBlob<TDetails, TMapped>(IBlob<TDetails> blob, Func<TDetails, TMapped> detailsAsMapped)
    : BlobEnvelope<TMapped>(() => detailsAsMapped(blob.Details()), blob.RawData, blob.WriteTo);

/// <summary>Extensions for blobs.</summary>
public static partial class BlobSmarts
{
    /// <summary>Blob with its details mapped by the function.</summary>
    public static MappedBlob<TDetails, TMapped> Mapped<TDetails, TMapped>(
        this IBlob<TDetails> blob, Func<TDetails, TMapped> detailsAsMapped
    ) =>
        new(blob, detailsAsMapped);
}
