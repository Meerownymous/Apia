using System.Collections.Concurrent;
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
    : MemorizingEnvelope(() => BranchWithCleanup(recallAsBlobRecall, contents, new RemovalForgivingContents(contents), identity, inner, [], [], new()))
{
    private static IBranch BranchWithCleanup(
        Func<IRecall, IRecall> recallAsBlobRecall,
        IContents contents,
        IContents forgivingContents,
        IIdentity<TDetails> identity,
        IMemory inner,
        List<Guid> writtenLocations,
        List<Guid> unnamedLocations,
        ConcurrentDictionary<Guid, BlobPiece<TDetails>> savedPieces
    ) =>
        new BlobBranch<TDetails>(
            recallAsBlobRecall,
            new LocationNotingContents(contents, unnamedLocations),
            writtenLocations,
            identity,
            savedPieces,
            new PieceJoiningBranch<TDetails>(
                forgivingContents,
                inner,
                savedPieces,
                new RawDataRemovingBranch<TDetails>(
                    forgivingContents,
                    writtenLocations,
                    unnamedLocations,
                    savedPieces,
                    inner.Recall(),
                    inner.NewBranch()
                )
            )
        );
}
