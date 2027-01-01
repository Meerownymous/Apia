using Apia.Identity;
using Apia.Sources;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>Memory that stores blobs too.</summary>
// The details and the location of a blob are entities, and its raw data is stored in the contents.
public sealed class BlobMemory<TDetails> : MemoryEnvelope
{
    public BlobMemory(IContents contents, IIdentity<TDetails> identity, IMemory inner)
        : this(
            new PresetObjectSource<Func<IRecall, IEntities<IBlob<TDetails>>>>(recall =>
                new ConditionResolvingEntities<IBlob<TDetails>>(
                    new BlobEntities<TDetails>(
                        identity,
                        recall.Entities<TDetails>(),
                        recall.Entities<BlobLocation<TDetails>>(),
                        contents
                    )
                )
            ),
            new PresetObjectSource<Func<IRecall, IEntities<IncompleteNewBlob<IBlob<TDetails>>>>>(recall =>
                new IncompleteBlobEntities<TDetails>(
                    recall.Entities<BlobLocation<TDetails>>(),
                    recall.Entities<BlobPiece<TDetails>>(),
                    inner.Recall()
                        .Entities<BlobPiece<TDetails>>(),
                    contents
                )
            ),
            contents,
            new RemovalForgivingContents(contents),
            identity,
            inner
        )
    {
    }

    private BlobMemory(
        PresetObjectSource<Func<IRecall, IEntities<IBlob<TDetails>>>> blobEntities,
        PresetObjectSource<Func<IRecall, IEntities<IncompleteNewBlob<IBlob<TDetails>>>>> incompleteBlobs,
        IContents contents,
        IContents forgivingContents,
        IIdentity<TDetails> identity,
        IMemory inner
    )
        : base(
            () => new BlobRecall<TDetails>(blobEntities, incompleteBlobs, inner.Recall()),
            () =>
                new BlobMemorizing<TDetails>(
                    recall => new BlobRecall<TDetails>(blobEntities, incompleteBlobs, recall),
                    contents,
                    forgivingContents,
                    identity,
                    inner
                )
        )
    {
    }
}
