using Apia.Identity;
using OneOf;

namespace Apia.Blobs;

/// <summary>Blob types holding nothing yet, the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyBlobs : IBlobs
{
    public OneOf<IBlobType<T>, None> Type<T>() => new None();

    public OneOf<IIdentity<T>, None> Identity<T>() => new None();
}
