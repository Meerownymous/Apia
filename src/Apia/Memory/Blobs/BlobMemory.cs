using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given memory, which keeps blobs as well: their details and locations as entities, raw data in the contents.
/// </summary>
public sealed class BlobMemory<TDetails> : MemoryEnvelope
{
    /// <summary>The given memory, which keeps the raw data of its blobs in the contents.</summary>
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
        PresetKindValues<Func<IRecall, IEntities<IBlob<TDetails>>>> recallAsBlobs,
        IContents contents,
        IIdentity<TDetails> identity,
        IMemory inner
    )
        : base(
            () => new BlobRecall<TDetails>(recallAsBlobs, inner.Recall()),
            () => new BlobMemorizing<TDetails>(recallAsBlobs, contents, identity, inner)
        )
    {
    }
}
