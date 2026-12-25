using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>The given memory, which stores blobs too.</summary>
// The details and the location of a blob are entities, and its raw data lies in the contents.
public sealed class BlobMemory<TDetails> : MemoryEnvelope
{
    /// <summary>The given memory, which keeps the raw data of blobs in the contents.</summary>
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
