using System.Linq.Expressions;
using OneOf;

namespace Apia.Blobs;

/// <summary>Blob types that answer as the ones given.</summary>
public abstract class BlobsEnvelope : IBlobs
{
    private readonly IBlobs inner;

    /// <summary>The blob types that answer as the ones given.</summary>
    public BlobsEnvelope(IBlobs inner) => this.inner = inner;

    public OneOf<IBlobType<T>, None> Type<T>() => inner.Type<T>();

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => inner.Identity<T>();
}
