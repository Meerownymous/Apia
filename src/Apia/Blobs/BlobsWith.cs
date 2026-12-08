using System.Linq.Expressions;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given blob types, extended by <see cref="Blob{T}"/> over details of type TDetails.</summary>
public sealed class BlobsWith<TDetails>(IBlobs inner) : IBlobs
{
    private readonly BlobOf<TDetails> type = new();
    private readonly Expression<Func<Blob<TDetails>, Guid>> identity = blob => blob.Id;
    private readonly Expression<Func<StoredBlob<TDetails>, Guid>> stored = blob => blob.Id;

    public OneOf<IBlobType<T>, None> Type<T>() =>
        type is IBlobType<T> asked
            ? OneOf<IBlobType<T>, None>.FromT0(asked)
            : inner.Type<T>();

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        identity is Expression<Func<T, Guid>> asked
            ? asked
            : Stored<T>();

    /// <summary>The id of the stored form of these blobs where T is that form, else what the inner blob types answer.</summary>
    private OneOf<Expression<Func<T, Guid>>, None> Stored<T>() =>
        stored is Expression<Func<T, Guid>> asked
            ? asked
            : inner.Identity<T>();
}
