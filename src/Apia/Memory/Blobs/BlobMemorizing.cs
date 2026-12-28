using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Memory.Blobs;

/// <summary>Memorizing whose branches save and delete blobs too.</summary>
public sealed class BlobMemorizing<TDetails>(
    Func<IRecall, IRecall> recallAsBlobRecall,
    IContents contents,
    IIdentity<TDetails> identity,
    IMemory inner
)
    : MemorizingEnvelope(() => WithRawDataRemoval(recallAsBlobRecall, contents, identity, inner, [], []))
{
    private static IBranch WithRawDataRemoval(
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
