using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Memory.Blobs;

/// <summary>The memorizing of the given memory, whose branches save and delete blobs as well.</summary>
public sealed class BlobMemorizing<TDetails>(
    Func<IRecall, IRecall> recallAsBlobRecall,
    IContents contents,
    IIdentity<TDetails> identity,
    IMemory inner
)
    : MemorizingEnvelope(() => Tidied(recallAsBlobRecall, contents, identity, inner, [], []))
{
    /// <summary>
    /// A branch of the memory, noting the raw data it writes and the raw data it leaves without a blob.
    /// </summary>
    private static IBranch Tidied(
        Func<IRecall, IRecall> recallAsBlobRecall,
        IContents contents,
        IIdentity<TDetails> identity,
        IMemory inner,
        List<Guid> writtenLocations,
        List<Guid> unnamedLocations
    ) =>
        new BlobBranch<TDetails>(
            recallAsBlobRecall,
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
