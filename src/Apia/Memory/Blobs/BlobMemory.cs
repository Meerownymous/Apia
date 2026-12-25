using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>Memory that stores blobs too.</summary>
// Details and location of a blob are entities, its raw data lies in the contents.
public sealed class BlobMemory<TDetails> : MemoryEnvelope
{
    public BlobMemory(IContents contents, IIdentity<TDetails> identity, IMemory inner)
        : this(
            new PresetKindValues<Func<IRecall, IEntities<IBlob<TDetails>>>>(recall =>
                new ConditionResolvingEntities<IBlob<TDetails>>(
                    new BlobEntities<TDetails>(
                        identity,
                        recall.Entities<TDetails>(),
                        recall.Entities<BlobLocation<TDetails>>(),
                        contents
                    )
                )
            ),
            contents,
            identity,
            inner
        )
    {
    }

    private BlobMemory(
        PresetKindValues<Func<IRecall, IEntities<IBlob<TDetails>>>> blobEntities,
        IContents contents,
        IIdentity<TDetails> identity,
        IMemory inner
    )
        : base(
            () => new BlobRecall<TDetails>(blobEntities, inner.Recall()),
            () =>
                new BlobMemorizing<TDetails>(
                    recall => new BlobRecall<TDetails>(blobEntities, recall),
                    contents,
                    identity,
                    inner
                )
        )
    {
    }
}
