using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>All entities of the given recall, and blobs with them.</summary>
public sealed class AllBlobEntities<TDetails>(IIdentity<TDetails> identity, IContents contents, IRecall inner)
    : IAllEntities
{
    private readonly ComparedOwnKind<IEntities<IBlob<TDetails>>> blobsKind = new();

    public IEntities<T> Entities<T>() =>
        blobsKind.Value(
            this,
            static entities => entities.Blobs(),
            static entities => entities.Inner<T>()
        );

    /// <summary>The entities of the given recall.</summary>
    private IEntities<T> Inner<T>() => inner.Entities<T>();

    /// <summary>The blobs, their details and locations kept as entities of the recall.</summary>
    private IEntities<IBlob<TDetails>> Blobs() =>
        new BlobEntities<TDetails>(
            identity,
            inner.Entities<TDetails>(),
            inner.Entities<BlobLocation<TDetails>>(),
            contents
        );
}
