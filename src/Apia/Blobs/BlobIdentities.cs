using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given identities, extended by the ids of the given blob types and of their stored forms.</summary>
public sealed class BlobIdentities(IBlobs blobs, IIdentities inner) : IIdentities
{
    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        blobs.Identity<T>() is { Value: Expression<Func<T, Guid>> stated }
            ? stated
            : inner.Identity<T>();
}
