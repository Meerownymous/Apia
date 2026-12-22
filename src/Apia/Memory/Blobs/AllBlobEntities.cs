using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>All entities of the given recall, and blobs with them.</summary>
public sealed class AllBlobEntities<TDetails>(IIdentity<TDetails> identity, IContents contents, IRecall inner)
    : IAllEntities
{
    public IEntities<T> Entities<T>()
    {
        var blobsKind = new ComparedOwnKind<IEntities<IBlob<TDetails>>>();
        return blobsKind.IsOwn<IEntities<T>>()
            ? blobsKind.Own<IEntities<T>>(
                Blobs()
            )
            : inner.Entities<T>();
    }

    /// <summary>The blobs, their details and locations kept as entities of the recall.</summary>
    private IEntities<IBlob<TDetails>> Blobs() =>
        new BlobEntities<TDetails>(
            identity,
            inner.Entities<TDetails>(),
            inner.Entities<BlobLocation<TDetails>>(),
            contents
        );
}
