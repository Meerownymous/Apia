using Apia.Identity;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given blob types, extended by <see cref="Blob{T}"/> over details of type TDetails.</summary>
public sealed class BlobsWith<TDetails>(IBlobs inner) : IBlobs
{
    private readonly BlobOf<TDetails> type = new();
    private readonly BlobIdentity<TDetails> identity = new();
    private readonly StoredBlobIdentity<TDetails> stored = new();

    public OneOf<IBlobType<T>, None> Type<T>()
        => type is IBlobType<T> asked
            ? OneOf<IBlobType<T>, None>.FromT0(asked)
            : inner.Type<T>();

    public OneOf<IIdentity<T>, None> Identity<T>()
        => identity is IIdentity<T> asked
            ? OneOf<IIdentity<T>, None>.FromT0(asked)
            : Stored<T>();

    /// <summary>The identity of the stored form of these blobs where T is that form, else what the inner blob types answer.</summary>
    private OneOf<IIdentity<T>, None> Stored<T>()
        => stored is IIdentity<T> asked
            ? OneOf<IIdentity<T>, None>.FromT0(asked)
            : inner.Identity<T>();
}
