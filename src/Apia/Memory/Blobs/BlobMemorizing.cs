using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>The memorizing of the given memory, whose branches save and delete blobs as well.</summary>
public sealed class BlobMemorizing<TDetails>(
    PresetKindValues<Func<IRecall, IEntities<IBlob<TDetails>>>> recallAsBlobs,
    IContents contents,
    IIdentity<TDetails> identity,
    IMemory inner
)
    : MemorizingEnvelope(() => Tidied(recallAsBlobs, contents, identity, inner, [], []))
{
    /// <summary>
    /// A branch of the memory, noting the raw data it writes and the raw data it leaves without a blob.
    /// </summary>
    private static IBranch Tidied(
        PresetKindValues<Func<IRecall, IEntities<IBlob<TDetails>>>> recallAsBlobs,
        IContents contents,
        IIdentity<TDetails> identity,
        IMemory inner,
        List<Guid> writtenLocations,
        List<Guid> unnamedLocations
    ) =>
        new BlobBranch<TDetails>(
            recallAsBlobs,
            new LocationNotingContents(contents, writtenLocations, unnamedLocations),
            identity,
            new RawDataRemovingBranch<TDetails>(
                contents,
                writtenLocations,
                unnamedLocations,
                inner.Recall(),
                inner.NewBranch()
            )
        );
}
