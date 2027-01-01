using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class MissingBytesQueryTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesEveryByte_BeforeAnyPieceIsSaved(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();

        Assert.Equal(
            [new RawDataRange(0, 9)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 9)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesEachGap_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 2, 9)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 6, 9)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(0, 2), new RawDataRange(4, 2), new RawDataRange(7, 2)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 9)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesTheGapOnce_WhenPiecesOverlap(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2, 3, 4], 0, 9)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [2], 1, 9)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(4, 5)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 9)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesNoByte_OnceThePiecesAreThere(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        Assert.Equal(
            [],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesNoByte_WhenAPieceCameAgainAfterTheLastOne(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        Assert.Equal(
            [],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesNoByte_OfAWholeBlobSavedAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await AssertMemory.Commits(() =>
            memory.Commit(branch =>
                branch.SaveBlob(
                    new Poster(id, "Night"),
                    new MemoryStream([1, 2, 3])
                )
            )
        );

        Assert.Equal(
            [],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesEveryByte_OfAnEmptyWholeThatWasNeverSaved(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();

        Assert.Equal(
            [new RawDataRange(0, 0)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 0)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesNoByte_OfAnEmptyWholeThatWasSaved(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [], 0, 0)
            .Plant(memory);

        Assert.Equal(
            [],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 0)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_LeavesOutAPiece_OfOtherDetails(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [3], 2, 3)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(2, 1)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_LeavesOutAPiece_OfAnotherSize(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 4)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(2, 1)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesTheNewBytes_WhileTheReplacedBlobIsStillThere(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [1, 2, 3], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(1, 2)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesEveryByte_WhenTheWholeBlobHasAnotherSize(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2, 3], 0, 3)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(0, 4)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(id, new Poster(id, "Night"), 4)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesEveryByte_WhenTheScopeForbidsTheDetails(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(0, 3)],
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .Recall()
                .Projection(
                    new MissingBytesQuery<Scan>(id, new Scan(id, ownerId), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesTheGap_WhenTheScopeIncludesTheDetails(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(1, 2)],
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId))
                .Recall()
                .Projection(
                    new MissingBytesQuery<Scan>(id, new Scan(id, ownerId), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesEveryByte_WhenTheScopeForbidsAWholeBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2, 3], 0, 3)
            .Plant(memory);

        Assert.Equal(
            [new RawDataRange(0, 3)],
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .Recall()
                .Projection(
                    new MissingBytesQuery<Scan>(id, new Scan(id, ownerId), 3)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeEntities_Matching_LeavesOutAPiece_OfForbiddenDetails(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantablePiece<Scan>(new Scan(Guid.NewGuid(), Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);

        Assert.Empty(
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .Entities<BlobPiece<Scan>>()
                .Matching(piece => piece.BlobSizeBytes == 3)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesTheLastPiece_WhenNobodyJoinedThePieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var details = new Poster(Guid.NewGuid(), "Night");
        var fingerprint = new JsonIdentity<Poster>()
            .Of(details);
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(
                    new BlobPiece<Poster>(
                        Guid.NewGuid(),
                        details.PosterId,
                        details,
                        fingerprint,
                        0,
                        2,
                        3,
                        DateTime.UtcNow.AddMinutes(-1)
                    )
                );
                await branch.Save(
                    new BlobPiece<Poster>(
                        Guid.NewGuid(),
                        details.PosterId,
                        details,
                        fingerprint,
                        2,
                        1,
                        3,
                        DateTime.UtcNow
                    )
                );
            })
        );

        Assert.Equal(
            [new RawDataRange(2, 1)],
            await memory.Recall()
                .Projection(
                    new MissingBytesQuery<Poster>(details.PosterId, details, 3)
                )
        );
    }
}
