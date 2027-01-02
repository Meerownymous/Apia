using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Apia.Tests.Scoping;
using Apia.Tests.Storing;
using Replycate;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class BlobPieceTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhateverOrderItsPiecesCameIn(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[300_000];
        Random.Shared.NextBytes(raw);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[200_000..], 200_000, 300_000)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[..100_000], 0, 300_000)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[100_000..200_000], 100_000, 300_000)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_HasTheLengthOfTheWhole(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[300_000];
        Random.Shared.NextBytes(raw);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[..100_000], 0, 300_000)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[100_000..200_000], 100_000, 300_000)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[200_000..], 200_000, 300_000)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();

        Assert.Equal(300_000, stream.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_ReadsOnFromTheOffsetSoughtTo_AcrossPieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[300_000];
        Random.Shared.NextBytes(raw);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[..100_000], 0, 300_000)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[100_000..200_000], 100_000, 300_000)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), raw[200_000..], 200_000, 300_000)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        stream.Seek(177_777, SeekOrigin.Begin);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw[177_777..], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesNoBytes_ForAnEmptyPieceOfAnEmptyWhole(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [], 0, 0)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Empty(copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersIncomplete_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersIncomplete_WhileAGapIsHiddenByARepeatedPiece(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 4)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 4)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);

        Assert.IsType<NoSuch<Guid>>(
            (
                await memory.Entities<IBlob<Poster>>()
                    .Entity(id)
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_All_LeavesOutABlob_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [1, 2], 0, 3)
            .Plant(memory);

        Assert.Empty(
            await memory.Blobs<Poster>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersMissing_ForABlobThatWasNeverSaved(IFreshMemories memories)
    {
        var id = Guid.NewGuid();

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memories.Memory(new EmptyWarps())
                    .Recall()
                    .Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_GivesTheReplacedBlob_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [7, 8], 0, 3)
            .Plant(memory);

        Assert.Equal(
            "Night",
            await memory.NewBranch()
                .Blobs<Poster>()
                .EntityOr(id, "missing", "incomplete")
                .Match(blob => blob.Details().Title, missing => missing, incomplete => incomplete)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBlobs_EntityOr_AnswersMissing_ForAnIncompleteBlobOfSomebodyElse(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                    .Blobs<Scan>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBlobs_EntityOr_AnswersMissing_ForAnIncompleteBlobThatAScopeOfBlobsExcludes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memory.Scoped(
                    new EntityScopes<IBlob<Scan>>(
                        blob => blob.Details().OwnerId == Guid.Empty,
                        () => new None(typeof(IBlob<Scan>))
                    )
                ).Blobs<Scan>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBlobs_EntityOr_AnswersIncomplete_ToTheOwner(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var scan = new Scan(Guid.NewGuid(), Guid.NewGuid());
        await new PlantablePiece<Scan>(scan, [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(scan.ScanId),
            (
                await memory.Scoped(new OwnerScopes<Scan>(owned => owned.OwnerId, scan.OwnerId))
                    .NewBranch()
                    .Blobs<Scan>()
                    .EntityOr(
                        scan.ScanId,
                        new NoSuch<Guid>(scan.ScanId),
                        new Incomplete<Guid>(scan.ScanId)
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBlobs_EntityOr_AnswersMissing_ForAnIncompleteBlobOfSomebodyElse_WhenTheScopesOnlyCoverBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memory
                    .Scoped(
                        new SingleEntityScopes<IBlob<Scan>>(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                    ).Blobs<Scan>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBlobs_EntityOr_AnswersIncomplete_ToTheOwner_WhenTheScopesOnlyCoverBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1], 0, 3)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(id),
            (
                await memory
                    .Scoped(new SingleEntityScopes<IBlob<Scan>>(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId)))
                    .Blobs<Scan>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Delete_Throws_ForAnIncompleteBlobOfSomebodyElse(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
            .NewBranch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => branch.Delete<IBlob<Scan>>(id));
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_DeleteOfTheDetails_Throws_ForAnIncompleteBlobOfSomebodyElse(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
            .NewBranch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => branch.Delete<Scan>(id));
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_DeleteOfTheDetails_RemovesThePieces_OfTheOwner(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var scan = new Scan(Guid.NewGuid(), Guid.NewGuid());
        await new PlantablePiece<Scan>(scan, [1], 0, 3)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Scan>(owned => owned.OwnerId, scan.OwnerId))
            .NewBranch();
        await branch.Delete<Scan>(scan.ScanId);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            [new RawDataRange(0, 3)],
            await memory.Recall()
                .Projection(new MissingBytesQuery<Scan>(scan.ScanId, scan, 3))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Delete_Commits_ForAnEntityWithoutBlobsThatIsMissing(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .Scoped(new EntityScopes<Post>(post => post.Content == "Night"))
            .NewBranch();
        await branch.Delete<Post>(Guid.NewGuid());

        Assert.IsType<Committed>(
            (await branch.Commit()).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_DeleteOfTheDetails_KeepsThePieces_OfSomebodyElse(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2], 0, 3)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
            .NewBranch();
        await Record.ExceptionAsync(() => branch.Delete<Scan>(id));
        await AssertBranch.Commits(() => branch.Commit());
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [3], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Scan>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Delete_KeepsThePieces_OfSomebodyElse(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2], 0, 3)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
            .NewBranch();
        await Record.ExceptionAsync(() => branch.Delete<IBlob<Scan>>(id));
        await AssertBranch.Commits(() => branch.Commit());
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [3], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Scan>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_All_LeavesOutABlob_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [1, 2], 0, 3)
            .Plant(memory);

        Assert.Empty(
            await memory.Entities<Poster>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Matching_FindsTheDetails_OnceThePiecesAreThere(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        Assert.Equal(
            [new Poster(id, "Night")],
            await memory.Entities<Poster>()
                .Matching(poster => poster.Title == "Night")
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheLaterBytes_WhenAPieceCameTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [9, 9], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenPiecesOverlap(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2, 3], 0, 5)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [2, 3, 4, 5], 1, 5)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3, 4, 5], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenAPieceThatEndedEarlyCameAgain(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Save_Throws_ForAPieceThatReachesPastTheWhole(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [2, 3, 4], 1, 3)
                .Plant(memory)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Save_Throws_ForAPieceBeforeTheFirstByte(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [2], -1, 3)
                .Plant(memory)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_RemovesTheRawData_OfAPieceThatBrokeOff(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        await Record.ExceptionAsync(() =>
            new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [2, 3, 4], 1, 3)
                .Stage(memory.NewBranch())
        );

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheReplacedBytes_WhileAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [7, 8], 0, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheNewBytes_OnceThePiecesAreThere(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [7, 8], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [9], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([7, 8, 9], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheNewBytes_WhenPiecesReplacedPieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [7, 8], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [9], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([7, 8, 9], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesOnlyTheReplacedRawData_OnceThePiecesAreThere(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [7, 8], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [9], 2, 3)
            .Plant(memory);

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawDataOfARepeatedPiece_OnceThePiecesAreThere(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [9, 9], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersIncomplete_WhenThePiecesHaveOtherDetails(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Day"), [9], 2, 3)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersIncomplete_WhenThePiecesHaveAnotherSize(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 4)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [9], 2, 3)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersMissing_WhenTheCommitOfAPieceWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var user = new User(Guid.NewGuid(), "Ada");
        await new PlantableEntities<User>(user)
            .Plant(memory);
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        await new PlantableEntities<User>(user with { Username = "Ralph" })
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Stage(stale);
        _ = await stale.Commit();

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesThePiece_WhenItWentStale(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var user = new User(Guid.NewGuid(), "Ada");
        await new PlantableEntities<User>(user)
            .Plant(memory);
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        await new PlantableEntities<User>(user with { Username = "Ralph" })
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [1, 2], 0, 3)
            .Stage(stale);
        _ = await stale.Commit();

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersMissing_WhenTheCommitOfAPieceFailed(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new ReadOnlyStore<Comment>());
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Stage(branch);
        await branch.Save(new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Nice", DateTime.UtcNow));
        await Record.ExceptionAsync(branch.Commit);

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenTheAnswerOfACommitWasLost(IFreshMemories memories)
    {
        var inner = memories.Memory(new EmptyWarps());
        var contents = new RamContents();
        var identity = new AsIdentity<Poster>(poster => poster.PosterId);
        var memory = new BlobMemory<Poster>(contents, identity, inner);
        var id = Guid.NewGuid();
        await Record.ExceptionAsync(() =>
            new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
                .Plant(
                    new BlobMemory<Poster>(
                        contents,
                        identity,
                        new AnswerLosingMemory(inner)
                    )
                )
        );
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_AmongWhatAPieceWrote(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Stage(branch);

        Assert.Equal(
            [new Changed(typeof(IBlob<Poster>), id)],
            await branch.Commit()
                .Match(committed => committed.Changes, _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersMissing_WhenAnIncompleteBlobWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(async branch => await branch.Delete<IBlob<Poster>>(id)));

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesThePieces_WhenTheBlobIsDeleted(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(async branch => await branch.Delete<IBlob<Poster>>(id)));

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blobs_EntityOr_AnswersIncomplete_WhenTheBlobWasDeletedBeforeItsLastPieceCame(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(async branch => await branch.Delete<IBlob<Poster>>(id)));
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        Assert.Equal(
            new Incomplete<Guid>(id),
            (
                await memory.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_IsNeverStale_WhenScopedPiecesAreSavedAtTheSameTime(IFreshMemories memories)
    {
        var ownerId = Guid.NewGuid();
        var memory = memories.Memory(new EmptyWarps())
            .Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId));
        var details = new Scan(Guid.NewGuid(), ownerId);
        var branches = Enumerable.Range(0, 20)
            .Select(_ => memory.NewBranch())
            .ToList();
        await Task.WhenAll(
            branches.Select((branch, index) =>
                new PlantablePiece<Scan>(details, [(byte)index], index, 20)
                    .Stage(branch)
            )
        );

        Assert.All(
            await Task.WhenAll(branches.Select(branch => branch.Commit())),
            outcome => Assert.IsType<Committed>(outcome.Value)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenItsPiecesAreSavedAtTheSameTime(IFreshMemories memories)
    {
        var ownerId = Guid.NewGuid();
        var memory = memories.Memory(new EmptyWarps())
            .Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId));
        var details = new Scan(Guid.NewGuid(), ownerId);
        await Task.WhenAll(
            Enumerable.Range(0, 20)
                .Select(index =>
                    new PlantablePiece<Scan>(details, [(byte)index], index, 20)
                        .Plant(memory)
                )
        );
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Scan>>()
                .Entity(details.ScanId)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(
            Enumerable.Range(0, 20)
                .Select(index => (byte)index),
            copy.ToArray()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenEachPieceIsSavedTwiceAtTheSameTime(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await Task.WhenAll(
            Enumerable.Range(0, 20)
                .Select(index =>
                    new PlantablePiece<Poster>(new Poster(id, "Night"), [(byte)(index / 2)], index / 2, 10)
                        .Plant(memory)
                )
        );
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7, 8, 9], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_ReadsBoundedChunks_WhenAHundredPiecesArriveAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var asked = Enumerable.Range(0, 100)
            .Select(_ => new List<int>())
            .ToArray();
        await Task.WhenAll(
            asked.Select(counts =>
                AssertMemory.Commits(() =>
                    memory.Commit(async branch =>
                        await branch.SaveBlob(
                            new Poster(Guid.NewGuid(), "Night"),
                            new PartialContent(new ReadSizeNotingStream(new byte[1_000_000], counts), 0, 2_000_000)
                        )
                    )
                )
            )
        );

        Assert.InRange(
            asked.Max(counts => counts.Max()),
            1,
            81920
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForAPieceTheScopeOfItsDetailsForbids(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new PlantablePiece<Scan>(new Scan(Guid.NewGuid(), Guid.NewGuid()), [1], 0, 3)
                .Plant(memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid())))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForAPieceOfAnIncompleteBlobOfSomebodyElse(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1], 0, 3)
            .Plant(memory);
        var otherId = Guid.NewGuid();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new PlantablePiece<Scan>(new Scan(id, otherId), [1], 0, 3)
                .Plant(memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, otherId)))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForTheLastPiece_OnceTheBlobOfSomebodyElseIsWhole(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await new PlantablePiece<Scan>(new Scan(id, otherId), [1], 0, 2)
            .Plant(memory);
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [1], 0, 2)
            .Plant(memory);
        await new PlantablePiece<Scan>(new Scan(id, ownerId), [2], 1, 2)
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new PlantablePiece<Scan>(new Scan(id, otherId), [2], 1, 2)
                .Plant(memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, otherId)))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Commit_IsStale_WhenTheBlobOfSomebodyElseBecameWholeSinceTheSave(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, otherId))
            .NewBranch();
        await new PlantablePiece<Scan>(new Scan(id, otherId), [1, 2], 0, 2)
            .Stage(branch);
        await new PlantablePiece<Scan>(new Scan(id, Guid.NewGuid()), [1, 2], 0, 2)
            .Plant(memory);

        Assert.IsType<Stale>(
            (await branch.Commit()).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Commit_WorksForBothOwners_WhenTwoClaimTheSameIdAtTheSameTime(IFreshMemories memories)
    {
        var memory = new BlobMemory<Scan>(
            new RamContents(),
            new AsIdentity<Scan>(scan => scan.ScanId),
            new CommitGatedMemory(
                memories.Memory(new EmptyWarps()),
                2
            )
        );
        var id = Guid.NewGuid();
        var branches = new List<IBranch>();
        foreach (var ownerId in new[] { Guid.NewGuid(), Guid.NewGuid() })
        {
            var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId))
                .NewBranch();
            await new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2], 0, 2)
                .Stage(branch);
            branches.Add(branch);
        }

        Assert.All(
            await Task.WhenAll(branches.Select(branch => branch.Commit())),
            outcome => Assert.IsType<Committed>(outcome.Value)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Commit_RemovesNoRawData_WhenTwoClaimTheSameIdAtTheSameTime(IFreshMemories memories)
    {
        var removed = new List<Guid>();
        var memory = new BlobMemory<Scan>(
            new RWChangeNotingContents(new RamContents(), [], removed),
            new AsIdentity<Scan>(scan => scan.ScanId),
            new CommitGatedMemory(
                memories.Memory(new EmptyWarps()),
                2
            )
        );
        var id = Guid.NewGuid();
        var branches = new List<IBranch>();
        foreach (var ownerId in new[] { Guid.NewGuid(), Guid.NewGuid() })
        {
            var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId))
                .NewBranch();
            await new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2], 0, 2)
                .Stage(branch);
            branches.Add(branch);
        }
        await Task.WhenAll(
            branches.Select(branch =>
                AssertBranch.Commits(() => branch.Commit())
            )
        );

        Assert.Empty(removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Save_ThrowsForTheSecondOwner_WhenBothSendTheirPieceAgain(IFreshMemories memories)
    {
        var memory = new BlobMemory<Scan>(
            new RamContents(),
            new AsIdentity<Scan>(scan => scan.ScanId),
            new CommitGatedMemory(
                memories.Memory(new EmptyWarps()),
                2
            )
        );
        var id = Guid.NewGuid();
        var ownerIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var branches = new List<IBranch>();
        foreach (var ownerId in ownerIds)
        {
            var branch = memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId))
                .NewBranch();
            await new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2], 0, 2)
                .Stage(branch);
            branches.Add(branch);
        }
        await Task.WhenAll(
            branches.Select(branch =>
                AssertBranch.Commits(() => branch.Commit())
            )
        );
        var first = await AssertMemory.Finds(() =>
            memory.Entities<Scan>()
                .Entity(id)
        );
        var refusedIds = new List<Guid>();
        foreach (var ownerId in ownerIds)
            if (
                await Record.ExceptionAsync(() =>
                    new PlantablePiece<Scan>(new Scan(id, ownerId), [1, 2], 0, 2)
                        .Plant(memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, ownerId)))
                ) is UnauthorizedAccessException
            )
                refusedIds.Add(ownerId);

        Assert.Equal(
            ownerIds.Except([first.OwnerId]),
            refusedIds
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_Works_WhenTheTitleIsEditedMeanwhile(IFreshMemories memories)
    {
        var stored = memories.Memory(new EmptyWarps());
        var contents = new RamContents();
        var identity = new AsIdentity<Album>(album => album.AlbumId);
        var memory = new BlobMemory<Album>(contents, identity, stored);
        var id = Guid.NewGuid();
        await new PlantableBlob<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [7])
            .Plant(memory);
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [1, 2], 0, 3)
            .Plant(memory);
        var branch = new BlobMemory<Album>(
            contents,
            identity,
            new CommitFollowingMemory(
                stored,
                () => memory.Commit(async edit => await edit.Save(new Album(id, "Day", [], DayOfWeek.Friday)))
            )
        ).NewBranch();
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [3], 2, 3)
            .Stage(branch);

        Assert.IsType<Committed>(
            (await branch.Commit()).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_RawData_StaysAsItWas_WhenTheTitleIsEditedDuringTheLastCommit(IFreshMemories memories)
    {
        var stored = memories.Memory(new EmptyWarps());
        var contents = new RamContents();
        var identity = new AsIdentity<Album>(album => album.AlbumId);
        var memory = new BlobMemory<Album>(contents, identity, stored);
        var id = Guid.NewGuid();
        await new PlantableBlob<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [7])
            .Plant(memory);
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [1, 2], 0, 3)
            .Plant(memory);
        var branch = new BlobMemory<Album>(
            contents,
            identity,
            new CommitFollowingMemory(
                stored,
                () => memory.Commit(async edit => await edit.Save(new Album(id, "Day", [], DayOfWeek.Friday)))
            )
        ).NewBranch();
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [3], 2, 3)
            .Stage(branch);
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Album>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal([7], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task MissingBytesQuery_NamesTheLastPiece_WhenTheTitleIsEditedDuringItsCommit(IFreshMemories memories)
    {
        var stored = memories.Memory(new EmptyWarps());
        var contents = new RamContents();
        var identity = new AsIdentity<Album>(album => album.AlbumId);
        var memory = new BlobMemory<Album>(contents, identity, stored);
        var id = Guid.NewGuid();
        await new PlantableBlob<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [7])
            .Plant(memory);
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [1, 2], 0, 3)
            .Plant(memory);
        var branch = new BlobMemory<Album>(
            contents,
            identity,
            new CommitFollowingMemory(
                stored,
                () => memory.Commit(async edit => await edit.Save(new Album(id, "Day", [], DayOfWeek.Friday)))
            )
        ).NewBranch();
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [3], 2, 3)
            .Stage(branch);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            [new RawDataRange(2, 1)],
            await memory.Recall()
                .Projection(new MissingBytesQuery<Album>(id, new Album(id, "Night", [], DayOfWeek.Friday), 3))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_RawData_GivesTheNewBytes_WhenTheLastPieceIsSentAgainAfterAnEditOfTheTitle(IFreshMemories memories)
    {
        var stored = memories.Memory(new EmptyWarps());
        var contents = new RamContents();
        var identity = new AsIdentity<Album>(album => album.AlbumId);
        var memory = new BlobMemory<Album>(contents, identity, stored);
        var id = Guid.NewGuid();
        await new PlantableBlob<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [7])
            .Plant(memory);
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [1, 2], 0, 3)
            .Plant(memory);
        var branch = new BlobMemory<Album>(
            contents,
            identity,
            new CommitFollowingMemory(
                stored,
                () => memory.Commit(async edit => await edit.Save(new Album(id, "Day", [], DayOfWeek.Friday)))
            )
        ).NewBranch();
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [3], 2, 3)
            .Stage(branch);
        await AssertBranch.Commits(() => branch.Commit());
        await new PlantablePiece<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [3], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Album>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenOneCommitSavedAllPieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[300_000];
        Random.Shared.NextBytes(raw);
        await new Scenario(
            new PlantablePiece<Poster>(new Poster(id, "Night"), raw[100_000..200_000], 100_000, 300_000),
            new PlantablePiece<Poster>(new Poster(id, "Night"), raw[200_000..], 200_000, 300_000),
            new PlantablePiece<Poster>(new Poster(id, "Night"), raw[..100_000], 0, 300_000)
        ).Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesAPieceLeftForMoreThanAWeek_OnceAnotherBlobIsWhole(IFreshMemories memories)
    {
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), new List<Guid>(), removed)
        );
        var leftoverId = Guid.NewGuid();
        await new PlantableEntities<BlobPiece<Poster>>(
            new BlobPiece<Poster>(
                leftoverId,
                Guid.NewGuid(),
                new Poster(Guid.NewGuid(), "Old"),
                Guid.NewGuid(),
                0,
                1,
                2,
                DateTime.UtcNow.AddDays(-8)
            )
        ).Plant(memory);
        await new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [1], 0, 1)
            .Plant(memory);

        Assert.Equal([leftoverId], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_KeepsAPieceLeftForLessThanAWeek_WhenAnotherBlobIsWhole(IFreshMemories memories)
    {
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), new List<Guid>(), removed)
        );
        await new PlantableEntities<BlobPiece<Poster>>(
            new BlobPiece<Poster>(
                Guid.NewGuid(),
                Guid.NewGuid(),
                new Poster(Guid.NewGuid(), "Old"),
                Guid.NewGuid(),
                0,
                1,
                2,
                DateTime.UtcNow.AddDays(-6)
            )
        ).Plant(memory);
        await new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Night"), [1], 0, 1)
            .Plant(memory);

        Assert.Empty(removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task BranchBlobs_EntityOr_AnswersMissing_WhenTheBranchDeletedAnIncompleteBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Delete<IBlob<Poster>>(id);

        Assert.Equal(
            new NoSuch<Guid>(id),
            (
                await branch.Blobs<Poster>()
                    .EntityOr(id, new NoSuch<Guid>(id), new Incomplete<Guid>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(DurableTheoryMemoryBundle))]
    public async Task Blob_RawData_GivesThePieces_ThatReachedDifferentServersAtTheSameTime(ITheoryMemory backend)
    {
        var blueprint = new EntityBlueprint<Poster>(
            poster => poster.PosterId,
            new BlobFeature()
        );
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(Guid.NewGuid(), "Day"), [0], 0, 1)
            .Plant(blueprint.In(backend));
        await Task.WhenAll(
            Enumerable.Range(0, 6)
                .Select(index =>
                    new PlantablePiece<Poster>(new Poster(id, "Night"), [(byte)index], index, 6)
                        .Plant(blueprint.In(backend))
                )
        );
        var blob = await AssertMemory.Finds(() =>
            blueprint.In(backend)
                .Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([0, 1, 2, 3, 4, 5], copy.ToArray());
    }

    [Fact]
    public void Blueprint_IndexesAPiece_ByItsBlobAndByItsTime() =>
        Assert.Equal(
            2,
            new EntityBlueprint<Poster>(poster => poster.PosterId)
                .WithBlobs()
                .Indexes()
                .Of<BlobPiece<Poster>>()
                .Count
        );

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheStoredBytes_WhenAPieceCameInsideAnotherStream(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        byte[] stored = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9];
        await new PlantableBlob<Poster>(new Poster(id, "Night"), stored)
            .Plant(memory);
        var branch = memory.NewBranch();
        await Record.ExceptionAsync(() =>
            branch.SaveBlob(
                new Poster(id, "Night"),
                new LambdaContent(async () =>
                    new ReadOnlyStream(
                        await new PartialContent(new MemoryStream([10, 11, 12, 13, 14]), 0, 10)
                            .RawData()
                    )
                )
            )
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(stored, copy.ToArray());
    }

    [Fact]
    public async Task PartialContent_RawData_Throws()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            new PartialContent(new MemoryStream([1, 2]), 0, 3)
                .RawData()
        );
    }

    [Fact]
    public async Task PartialContent_WriteTo_Throws_ForContentsThatOnlyTakeTheWhole()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            new PartialContent(new MemoryStream([1, 2]), 0, 3)
                .WriteTo(new RamContents(), Guid.NewGuid())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheWhole_WhenAnotherContentPassedAPieceOn(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        foreach (var from in new[] { 0, 2 })
            await AssertMemory.Commits(() =>
                memory.Commit(branch =>
                    branch.SaveBlob(
                        new Poster(id, "Night"),
                        new StreamDelayingContent(
                            new PartialContent(new MemoryStream([7, 8]), from, 4),
                            () => Task.CompletedTask
                        )
                    )
                )
            );
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([7, 8, 7, 8], copy.ToArray());
    }
}
