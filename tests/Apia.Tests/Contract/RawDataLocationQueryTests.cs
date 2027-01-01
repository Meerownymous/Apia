using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Replycate;
using Xunit;
using Xunit.Sdk;

namespace Apia.Tests.Contract;

public sealed class RawDataLocationQueryTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesTheLocation_ThatTheContentsHold(IFreshMemories memories)
    {
        var contents = new RamContents();
        var memory = memories.Memory(new EmptyWarps(), contents);
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        var location = await memory.Recall()
            .Projection(new RawDataLocationQuery<Poster>(id))
            .Match(
                found => found,
                notFound => throw new XunitException($"The blob {notFound.Content()} was not found."),
                incomplete => throw new XunitException($"The blob {incomplete.Content()} lacks a piece."),
                noSingleLocation => throw new XunitException($"The blob {id} lies in pieces.")
            );
        await using var raw = await contents.RawData(location);

        Assert.Equal(3, raw.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_IsNoSingleLocation_WhenTheRawDataLiesInPieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        Assert.IsType<NoSingleLocation>(
            (
                await memory.Recall()
                    .Projection(new RawDataLocationQuery<Poster>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_IsIncomplete_WhenAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);

        Assert.IsType<Incomplete<Guid>>(
            (
                await memory.Recall()
                    .Projection(new RawDataLocationQuery<Poster>(id))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_IsNotFound_WhenThereIsNoBlob(IFreshMemories memories) =>
        Assert.IsType<NoSuch<Guid>>(
            (
                await memories.Memory(new EmptyWarps())
                    .Recall()
                    .Projection(new RawDataLocationQuery<Poster>(Guid.NewGuid()))
            ).Value
        );

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_NamesTheLocation_ToTheOwner(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var scan = new Scan(Guid.NewGuid(), Guid.NewGuid());
        await new PlantableBlob<Scan>(scan, [1, 2, 3])
            .Plant(memory);
        var location = await memory.Recall()
            .Projection(new RawDataLocationQuery<Scan>(scan.ScanId));

        Assert.Equal(
            location,
            await memory.Scoped(new OwnerScopes<Scan>(stored => stored.OwnerId, scan.OwnerId))
                .Recall()
                .Projection(new RawDataLocationQuery<Scan>(scan.ScanId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_IsNotFound_WhenTheScopeForbidsTheBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var scan = new Scan(Guid.NewGuid(), Guid.NewGuid());
        await new PlantableBlob<Scan>(scan, [1, 2, 3])
            .Plant(memory);

        Assert.IsType<NoSuch<Guid>>(
            (
                await memory.Scoped(new OwnerScopes<Scan>(stored => stored.OwnerId, Guid.NewGuid()))
                    .Recall()
                    .Projection(new RawDataLocationQuery<Scan>(scan.ScanId))
            ).Value
        );
    }
}
