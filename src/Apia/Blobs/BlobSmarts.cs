namespace Apia.Blobs;

/// <summary>Fluent composition of <see cref="IBlobs"/> out of <see cref="BlobsWith{TDetails}"/>.</summary>
public static class BlobSmarts
{
    /// <summary>These blob types, extended by <see cref="AsBlob{T}"/> over details of type TDetails.</summary>
    public static IBlobs With<TDetails>(this IBlobs blobs) => new BlobsWith<TDetails>(blobs);
}
