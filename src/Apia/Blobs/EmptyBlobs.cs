using System.Linq.Expressions;
using OneOf;

namespace Apia.Blobs;

/// <summary>Blob types holding nothing yet, the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyBlobs : IBlobs
{
    public OneOf<IBlobType<T>, None> Type<T>() => new None();

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => new None();
}
