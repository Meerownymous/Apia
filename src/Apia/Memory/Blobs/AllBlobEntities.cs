using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>All entities of the given recall, and blobs with them.</summary>
public sealed class AllBlobEntities<TDetails>(IIdentity<TDetails> identity, IContents contents, IRecall inner)
    : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        BlobsKind.IsOwn<IEntities<T>>()
            ? BlobsKind.Own<IEntities<T>>(
                Blobs()
            )
            : inner.Entities<T>();

    /// <summary>The kind of the blobs, made where it is asked, for it holds nothing.</summary>
    private static ComparedOwnKind<IEntities<IBlob<TDetails>>> BlobsKind => new();

    /// <summary>The blobs, their details and locations kept as entities of the recall.</summary>
    private IEntities<IBlob<TDetails>> Blobs() =>
        new BlobEntities<TDetails>(
            identity,
            inner.Entities<TDetails>(),
            inner.Entities<BlobLocation<TDetails>>(),
            contents
        );
}
