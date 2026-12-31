using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Seeding;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Apia.Tests.Seeding;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class BlobUploadTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Details_AreReadable_WhileThePartsAreAwaited(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);

        Assert.Equal(
            new Poster(id, "Night"),
            await memory.Entities<Poster>()
                .EntityOrThrow(id)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_Throws_WhileThePartsAreAwaited(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [1, 2, 3])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        await Assert.ThrowsAsync<InvalidOperationException>(blob.Stream);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesThePartsInOrder_OnceCompleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesTheWholeRawData_OfPartsOfAnySize(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_HasTheLengthOfAllParts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();

        Assert.Equal(12_000_000, stream.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_ReadsOnFromTheOffsetSoughtTo_AcrossParts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        stream.Seek(7_222_222, SeekOrigin.Begin);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw[7_222_222..], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesNoBytes_WhenEmptyRawDataIsCompleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 0, 5_500_000)
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(Array.Empty<byte>(), copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_ArrivedParts_NamesTheParts_WrittenBeforeABreak(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        Assert.Equal(
            [0, 2],
            await blob.ArrivedParts()
                .Order()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_WritePart_Throws_WhenThePartIsTooShort(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            blob.WritePart(0, new MemoryStream([1]))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_WritePart_Throws_WhenThePartIsTooLong(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            blob.WritePart(0, new MemoryStream([1, 2, 3, 4]))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_ArrivedParts_LeavesOutAPart_ThatBrokeOff(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await Record.ExceptionAsync(() =>
            blob.WritePart(0, new MemoryStream([1]))
        );

        Assert.Empty(
            await blob.ArrivedParts()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_WritePart_Throws_WhenTheRawDataHasNoSuchPart(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            blob.WritePart(3, new MemoryStream([1]))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesTheLaterBytes_WhenAPartWasWrittenTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, new byte[5_500_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Save_Throws_WhenABlobIsCompletedWithoutAllItsParts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000])
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..])
            .Plant(memory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new CompletedBlobSeed<Poster>(id)
                .Plant(memory)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_WritePart_Throws_OnceCompleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [1, 2, 3])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            blob.WritePart(0, new MemoryStream([7, 7, 7]))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesTheReplacedBytes_WhileThePartsOfTheNewOnesAreAwaited(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Day"), 3, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [7, 8, 9])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesTheNewBytes_OnceTheReplacementIsCompleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Day"), 3, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [7, 8, 9])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([7, 8, 9], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheReplacedRawData_OnceTheReplacementIsCompleted(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Day"), 2, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [7, 8])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_WritesNoRawData_WhenABlobIsCompleted(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, new List<Guid>())
        );
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 2, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [7, 8])
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);

        Assert.Single(written);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Location_StaysTheSame_WhenItsUploadIsCompleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 2, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [7, 8])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        var location = await blob.Location();
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);

        Assert.Equal(location, await blob.Location());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheUpload_WhenTheCommitThatBeganItWentStale(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var user = new User(Guid.NewGuid(), "Ada");
        await new Seeds<User>(user)
            .Plant(memory);
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        await new Seeds<User>(user with { Username = "Ralph" })
            .Plant(memory);
        await stale.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new AwaitedContent(3, 5_500_000)
            )
        );
        await Record.ExceptionAsync(stale.CommitOrThrow);

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesThePartsInOrder_WhenTheCommitThatCompletedThemWentStaleFirst(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [1, 2, 3])
            .Plant(memory);
        var user = new User(Guid.NewGuid(), "Ada");
        await new Seeds<User>(user)
            .Plant(memory);
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        await new Seeds<User>(user with { Username = "Ralph" })
            .Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Stage(stale);
        await Record.ExceptionAsync(stale.CommitOrThrow);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheUpload_WhenItsBlobIsDeleted(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await new ArrivedPartSeed<Poster>(id, 0, [1, 2, 3])
            .Plant(memory);
        await memory.CommitOrThrow(async branch => await branch.Delete<IBlob<Poster>>(id));

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheOnlyUploadOfABlobIsDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await memory.CommitOrThrow(async branch => await branch.Delete<BlobUpload<Poster>>(id));

        Assert.False(
            await memory.Entities<Poster>()
                .Entity(id)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesTheReplacedBytes_WhenTheUploadOfTheNewOnesIsDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Day"), 3, 5_500_000)
            .Plant(memory);
        await memory.CommitOrThrow(async branch => await branch.Delete<BlobUpload<Poster>>(id));
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_WritePart_Throws_WhenARawDataSavedWholeClosedTheUpload(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            blob.WritePart(0, new MemoryStream([7, 7, 7]))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheEarlierUpload_WhenAnotherOneBegins(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 9, 5_500_000)
            .Plant(memory);

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Matching_FindsTheUploads_BegunBefore(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        await new BlobSeed<Poster>(new Poster(Guid.NewGuid(), "Day"), [1])
            .Plant(memory);
        var limit = DateTime.UtcNow.AddMinutes(1);

        Assert.Equal(
            [id],
            await memory.Entities<BlobUpload<Poster>>()
                .Matching(upload => upload.BegunAt < limit)
                .Select(upload => upload.Id)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_NamesTheSizesOfAnUpload_ForItsNextParts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000)
            .Plant(memory);

        Assert.Equal(
            (12_000_000, 5_500_000),
            await memory.Entities<BlobUpload<Poster>>()
                .Entity(id)
                .Match(
                    upload => (upload.SizeBytes, upload.PartBytes),
                    _ => throw new InvalidOperationException("NotFound")
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_WritePart_ReadsBoundedChunks_WhenAHundredUploadsRunAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var ids = Enumerable.Range(0, 100)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        await new Scenario(
            ids.Select(id => new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 1_000_000, 5_500_000))
                .ToArray<IPlantable>()
        ).Plant(memory);
        var askedCounts = ids.Select(_ => new List<int>())
            .ToArray();
        await Task.WhenAll(
            ids.Select(async (id, index) =>
            {
                var blob = await memory.Entities<IBlob<Poster>>()
                    .EntityOrThrow(id);
                await blob.WritePart(0, new ReadSizeNotingStream(new byte[1_000_000], askedCounts[index]));
            })
        );

        Assert.InRange(
            askedCounts.Max(asked => asked.Max()),
            1,
            81920
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForAnUploadTheScopeOfItsDetailsForbids(IFreshMemories memories)
    {
        var branch =
            memories.Memory(new EmptyWarps())
                .Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .NewBranch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await branch.Save<IBlob<Scan>>(
                new AsBlob<Scan>(
                    new Scan(Guid.NewGuid(), Guid.NewGuid()),
                    new AwaitedContent(3, 5_500_000)
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Save_Throws_ForPartsTooSmall(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new AwaitedBlobSeed<Poster>(new Poster(Guid.NewGuid(), "Night"), 12_000_000, 1_000_000)
                .Stage(branch)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_Stream_GivesThePartsInOrder_WhenOneCommitBeganAndCompletedIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new Scenario(
            new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000),
            new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000]),
            new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..]),
            new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000]),
            new CompletedBlobSeed<Poster>(id)
        ).Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(DurableTheoryMemoryBundle))]
    public async Task Blob_Stream_GivesTheParts_ThatReachedDifferentServers(ITheoryMemory backend)
    {
        var blueprint = new EntityBlueprint<Poster>(
            poster => poster.PosterId,
            new BlobFeature()
        );
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        foreach (
            var step in new IPlantable[]
            {
                new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 12_000_000, 5_500_000),
                new ArrivedPartSeed<Poster>(id, 0, raw[..5_500_000]),
                new ArrivedPartSeed<Poster>(id, 1, raw[5_500_000..11_000_000]),
                new ArrivedPartSeed<Poster>(id, 2, raw[11_000_000..]),
                new CompletedBlobSeed<Poster>(id),
            }
        )
            await step.Plant(
                blueprint.In(backend)
            );
        var blob = await blueprint.In(backend)
            .Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [Fact]
    public void Blueprint_IndexesTheTimeAnUploadBegan() =>
        Assert.Single(
            new EntityBlueprint<Poster>(poster => poster.PosterId)
                .WithBlobs()
                .Indexes()
                .Of<BlobUpload<Poster>>()
        );

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_WritePart_Throws_WhenAnotherUploadReplacedTheOneItWasReadWith(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            blob.WritePart(0, new MemoryStream([1, 2, 3]))
        );
    }
}
