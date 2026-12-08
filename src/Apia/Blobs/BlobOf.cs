using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Blobs;

/// <summary>The blob type <see cref="AsBlob{T}"/> over details of type TDetails.</summary>
public sealed class BlobOf<TDetails> : IBlobType<AsBlob<TDetails>>
{
    public IStore<AsBlob<TDetails>> Store(IStores stores, IContents contents, IStagedContents staged) =>
        new BlobStore<TDetails>(stores.Store<BlobHead<TDetails>>(), contents, staged);

    public IEntities<AsBlob<TDetails>> Entities(IEntitiesByType entities, IContents contents) =>
        new BlobEntities<TDetails>(entities.Entities<BlobHead<TDetails>>(), contents);

    public async Task<AsBlob<TDetails>> Staged(AsBlob<TDetails> blob, IStagedContents staged)
    {
        await using var raw = await blob.Stream();
        var content = await staged.Content<AsBlob<TDetails>>(blob.Id(), raw);
        return new AsBlob<TDetails>(blob.Id(), blob.Details(), content);
    }
}
