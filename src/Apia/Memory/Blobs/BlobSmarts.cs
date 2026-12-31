namespace Apia.Memory.Blobs;

/// <summary>Extensions for blobs.</summary>
public static class BlobSmarts
{
    /// <summary>Blob with its details mapped by the function.</summary>
    public static MappedBlob<TDetails, TMapped> MappedBlob<TDetails, TMapped>(
        this IBlob<TDetails> blob, Func<TDetails, TMapped> detailsAsMapped
    ) =>
        new(blob, detailsAsMapped);
}
