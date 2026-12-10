using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>All entities of the given recall, and blobs over details of type TDetails with them, their raw data from the given contents.</summary>
public sealed class AllBlobEntities<TDetails>(IContents contents, IRecall inner) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        typeof(T) == typeof(AsBlob<TDetails>)
            ? (IEntities<T>)Blobs()
            : inner.Entities<T>();

    /// <summary>The blobs, their details kept as entities of the recall.</summary>
    private IEntities<AsBlob<TDetails>> Blobs() =>
        new BlobEntities<TDetails>(inner.Entities<BlobHead<TDetails>>(), contents);
}
