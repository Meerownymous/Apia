using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>
/// Raw data of any size beside an entity, kept in the given contents: a type with this feature is saved and read as
/// <see cref="AsBlob{TDetails}"/>. One feature serves as many types as keep their raw data in these contents.
/// </summary>
public sealed class BlobFeature(IContents contents) : IFeature
{
    public IIdentities Identities<T>(IIdentities inner) => inner.With<BlobHead<T>>(head => head.Id);

    public IMemory Memory<T>(IIdentities identities, IWarps warps, IMemory inner) =>
        new BlobMemory<T>(
            contents,
            new GivenIdentity<T>(identities),
            warps,
            inner
        );
}
