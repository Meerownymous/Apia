using Apia.Memory.Blobs;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class ReadOnlyStreamTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_CannotBeWrittenTo(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();

        Assert.False(raw.CanWrite);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_CannotBeWrittenTo_WhenItLiesInPieces(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [1, 2], 0, 3)
            .Plant(memory);
        await new PlantablePiece<Poster>(new Poster(id, "Night"), [3], 2, 3)
            .Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();

        Assert.False(raw.CanWrite);
    }

    [Fact]
    public async Task GivenContent_Stream_CannotBeWrittenTo()
    {
        await using var raw = await new GivenContent(new MemoryStream([1, 2, 3]))
            .RawData();

        Assert.False(raw.CanWrite);
    }

    [Fact]
    public async Task PartialContent_Stream_CannotBeWrittenTo()
    {
        await using var raw = await new PartialContent(new MemoryStream([1, 2]), 0, 3)
            .RawData();

        Assert.False(raw.CanWrite);
    }

    [Fact]
    public async Task StoredContent_Stream_CannotBeWrittenTo()
    {
        var contents = new RamContents();
        var location = Guid.NewGuid();
        await contents.Write(location, new MemoryStream([1, 2, 3]));
        await using var raw = await new StoredContent(contents, location)
            .RawData();

        Assert.False(raw.CanWrite);
    }
}
