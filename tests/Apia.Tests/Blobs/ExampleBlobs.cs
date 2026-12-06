using Apia.Blobs;
using Apia.Tests.Entities;
using OneOf;
using Apia.Identity;

namespace Apia.Tests.Blobs;

/// <summary>The blob types of the example entities, shared by every backend: posters and invoice scans.</summary>
public sealed class ExampleBlobs : IBlobs
{
    private readonly IBlobs blobs = new EmptyBlobs().With<Poster>().With<Scan>();

    public OneOf<IBlobType<T>, None> Type<T>() => blobs.Type<T>();

    public OneOf<IIdentity<T>, None> Identity<T>() => blobs.Identity<T>();
}
