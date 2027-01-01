using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Xunit;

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
            .Projection(new RawDataLocationQuery<Poster>(id));
        await using var raw = await contents.RawData(location);

        Assert.Equal(3, raw.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_Throws_WhenTheRawDataLiesInPieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(new RawDataLocationQuery<Poster>(id))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_Throws_WhenAPieceIsMissing(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(new RawDataLocationQuery<Poster>(id))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Result_Throws_WhenThereIsNoBlob(IFreshMemories memories) => await
        Assert.ThrowsAsync<KeyNotFoundException>(() =>
            memories.Memory(new EmptyWarps())
                .Recall()
                .Projection(new RawDataLocationQuery<Poster>(Guid.NewGuid()))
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
    public async Task Result_Throws_WhenTheScopeForbidsTheBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var scan = new Scan(Guid.NewGuid(), Guid.NewGuid());
        await new PlantableBlob<Scan>(scan, [1, 2, 3])
            .Plant(memory);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            memory.Scoped(new OwnerScopes<Scan>(stored => stored.OwnerId, Guid.NewGuid()))
                .Recall()
                .Projection(new RawDataLocationQuery<Scan>(scan.ScanId))
        );
    }
}
