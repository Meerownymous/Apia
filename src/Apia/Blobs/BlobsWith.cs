using System.Linq.Expressions;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given blob types, extended by <see cref="Blob{T}"/> over details of type TDetails.</summary>
public sealed class BlobsWith<TDetails>(IBlobs inner) : IBlobs
{
    private readonly BlobOf<TDetails> type = new();
    private readonly Expression<Func<Blob<TDetails>, Guid>> identity = blob => blob.Id();
    private readonly Expression<Func<BlobHead<TDetails>, Guid>> head = blob => blob.Id;

    public OneOf<IBlobType<T>, None> Type<T>() =>
        type is IBlobType<T> asked
            ? OneOf<IBlobType<T>, None>.FromT0(asked)
            : inner.Type<T>();

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        identity is Expression<Func<T, Guid>> asked
            ? asked
            : Head<T>();

    /// <summary>The id of the head of these blobs where T is that head, else what the inner blob types answer.</summary>
    private OneOf<Expression<Func<T, Guid>>, None> Head<T>() =>
        head is Expression<Func<T, Guid>> asked
            ? asked
            : inner.Identity<T>();
}
