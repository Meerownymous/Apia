using Apia.Identity;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given blob types, extended by <see cref="Blob{T}"/> over details of type TDetails.</summary>
public sealed class BlobsWith<TDetails>(IBlobs inner) : IBlobs
{
    public OneOf<IBlobType<T>, None> Type<T>()
        => new BlobOf<TDetails>() is IBlobType<T> type
            ? OneOf<IBlobType<T>, None>.FromT0(type)
            : inner.Type<T>();

    public OneOf<IIdentity<T>, None> Identity<T>()
        => new BlobIdentity<TDetails>() is IIdentity<T> blob
            ? OneOf<IIdentity<T>, None>.FromT0(blob)
            : Stored<T>();

    /// <summary>The identity of the stored form of these blobs where T is that form, else what the inner blob types answer.</summary>
    private OneOf<IIdentity<T>, None> Stored<T>()
        => new StoredBlobIdentity<TDetails>() is IIdentity<T> stored
            ? OneOf<IIdentity<T>, None>.FromT0(stored)
            : inner.Identity<T>();
}
