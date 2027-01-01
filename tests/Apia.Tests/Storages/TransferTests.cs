using Apia.Test.Shared;
using System.Net;
using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Xunit;
using Xunit.Sdk;

namespace Apia.Tests.Storages;

public sealed class TransferTests
{
    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task RawDataUrl_GivesABrowser_TheFileThatAnotherOneSent(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        using var browser = new HttpClient();
        await new PlantableSentFile<Poster>(new Poster(id, "Night"), raw, storage, browser)
            .Plant(memory);
        var location = await memory.Recall()
            .Projection(new RawDataLocationQuery<Poster>(id))
            .Match(
                found => found,
                notFound => throw new XunitException($"The blob {notFound.Id} was not found."),
                incomplete => throw new XunitException($"The blob {incomplete.Id} lacks a piece."),
                noSingleLocation => throw new XunitException($"The blob {id} lies in pieces.")
            );

        Assert.Equal(
            raw,
            await browser.GetByteArrayAsync(
                storage.RawDataUrl(
                    location,
                    TimeSpan.FromMinutes(5)
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_WritesNoBytesItself_WhenTheContentsAreTheSameStorage(IStorage storage)
    {
        var written = new List<Guid>();
        var memory = new FreshRamMemories()
            .Memory(
                new EmptyWarps(),
                new RWChangeNotingContents(
                    storage.Contents(),
                    written,
                    new List<Guid>()
                )
            );
        var sentId = Guid.CreateVersion7();
        await storage.Send(sentId, [1, 2, 3]);
        await new PlantableContent<Poster>(
            new Poster(Guid.NewGuid(), "Night"),
            new PresentSentContent(storage, sentId)
        ).Plant(memory);

        Assert.Empty(written);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_KeepsTheFile_WhenTheContentsAreAnotherStorage(IStorage storage)
    {
        var memory = new FreshRamMemories()
            .Memory(new EmptyWarps(), new RamContents());
        var id = Guid.NewGuid();
        var sentId = Guid.CreateVersion7();
        await storage.Send(sentId, [1, 2, 3]);
        await new PlantableContent<Poster>(
            new Poster(id, "Night"),
            new PresentSentContent(storage, sentId)
        ).Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();

        Assert.Equal(3, raw.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Commit_RemovesTheCopy_WhenItIsStale(IStorage storage)
    {
        var removed = new List<Guid>();
        var memory = new FreshRamMemories()
            .Memory(
                new EmptyWarps(),
                new RWChangeNotingContents(
                    storage.Contents(),
                    new List<Guid>(),
                    removed
                )
            );
        var id = Guid.NewGuid();
        var sentId = Guid.CreateVersion7();
        await storage.Send(sentId, [1, 2, 3]);
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new PresentSentContent(storage, sentId)
        );
        await new PlantableBlob<Poster>(new Poster(id, "Day"), [7])
            .Plant(memory);
        await branch.Commit()
            .Switch(committed => throw new XunitException("The first commit was not stale."), stale => { });

        Assert.Single(removed);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_Works_OnceMore_AfterAStaleCommit(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var sentId = Guid.CreateVersion7();
        await storage.Send(sentId, [1, 2, 3]);
        var sent = new PlantableContent<Poster>(
            new Poster(id, "Night"),
            new PresentSentContent(storage, sentId)
        );
        var branch = memory.NewBranch();
        await sent.Stage(branch);
        await new PlantableBlob<Poster>(new Poster(id, "Day"), [7])
            .Plant(memory);
        await branch.Commit()
            .Switch(committed => throw new XunitException("The first commit was not stale."), stale => { });
        await sent.Plant(memory);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();

        Assert.Equal(3, raw.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_RemovesTheCopy_WhenReadingItBackFails(IStorage storage)
    {
        var sentId = Guid.CreateVersion7();
        var location = Guid.NewGuid();
        await storage.Send(sentId, [1, 2, 3]);
        await Record.ExceptionAsync(() =>
            new PresentSentContent(storage, sentId)
                .WriteTo(
                    new ReadFailingContents(storage.Contents()),
                    location
                )
        );

        await Assert.ThrowsAsync<MissingRawDataException>(() =>
            storage.Contents()
                .RawData(location)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_RemovesTheReplacedRawData(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Day"), [7])
            .Plant(memory);
        var replaced = await memory.Recall()
            .Projection(new RawDataLocationQuery<Poster>(id))
            .Match(
                found => found,
                notFound => throw new XunitException($"The blob {notFound.Id} was not found."),
                incomplete => throw new XunitException($"The blob {incomplete.Id} lacks a piece."),
                noSingleLocation => throw new XunitException($"The blob {id} lies in pieces.")
            );
        var sentId = Guid.CreateVersion7();
        await storage.Send(sentId, [1, 2, 3]);
        await new PlantableContent<Poster>(
            new Poster(id, "Night"),
            new PresentSentContent(storage, sentId)
        ).Plant(memory);

        await Assert.ThrowsAsync<MissingRawDataException>(() =>
            storage.Contents()
                .RawData(replaced)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task SavedBlob_StaysTheSame_WhenTheBrowserSendsAgain(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var sending = storage.SendingPlace(
            TimeSpan.FromMinutes(5)
        );
        using var browser = new HttpClient();
        using var firstBody = new FileBody([1, 2, 3]);
        using var first = await browser.PutAsync(sending.Url, firstBody);
        await new PlantableContent<Poster>(
            new Poster(id, "Night"),
            new PresentSentContent(storage, sending.Id)
        ).Plant(memory);
        using var secondBody = new FileBody([7, 8]);
        using var second = await browser.PutAsync(sending.Url, secondBody);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var raw = await blob.RawData();

        Assert.Equal(3, raw.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task SentContent_IsNoSuchFile_WhenNoFileWasSent(IStorage storage)
    {
        var id = Guid.CreateVersion7();
        storage.Contents();

        Assert.Equal(
            new NoSuchFile(id),
            (await storage.SentContent(id)).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task SentContent_GivesTheFile_ThatWasSent(IStorage storage)
    {
        var id = Guid.CreateVersion7();
        await storage.Send(id, [1, 2, 3]);
        await using var raw = await new PresentSentContent(storage, id)
            .RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_Throws_WhenTheFileVanishedSinceItWasFound(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var oldId = Guid.CreateVersion7(
            DateTimeOffset.UtcNow.AddDays(-2)
        );
        var newId = Guid.CreateVersion7();
        await storage.Send(oldId, [7]);
        await storage.Send(newId, [1, 2, 3]);
        var vanishing = await storage.SentContent(oldId)
            .Match(
                content => content,
                missing => throw new XunitException($"There is no file with the id {missing.Id}.")
            );
        await new PlantableContent<Poster>(
            new Poster(Guid.NewGuid(), "Night"),
            new PresentSentContent(storage, newId)
        ).Plant(memory);

        await Assert.ThrowsAsync<MissingSentFileException>(() =>
            new PlantableContent<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                vanishing
            ).Plant(memory)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_RemovesAFile_SentMoreThanADayAgo(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var oldId = Guid.CreateVersion7(
            DateTimeOffset.UtcNow.AddDays(-2)
        );
        var newId = Guid.CreateVersion7();
        await storage.Send(oldId, [7]);
        await storage.Send(newId, [1, 2, 3]);
        await new PlantableContent<Poster>(
            new Poster(Guid.NewGuid(), "Night"),
            new PresentSentContent(storage, newId)
        ).Plant(memory);

        Assert.Equal(
            new NoSuchFile(oldId),
            (await storage.SentContent(oldId)).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task SendingPlace_GivesAUrl_ThatExpires(IStorage storage)
    {
        var sending = storage.SendingPlace(
            TimeSpan.FromSeconds(1)
        );
        await Task.Delay(4_000);

        using var browser = new HttpClient();
        using var answerBody = new FileBody([1, 2, 3]);
        using var answer = await browser.PutAsync(sending.Url, answerBody);
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task RawDataUrl_GivesAUrl_ThatExpires(IStorage storage)
    {
        var location = Guid.NewGuid();
        await storage.Contents()
            .Write(location, new MemoryStream([1, 2, 3]));
        var url = storage.RawDataUrl(
            location,
            TimeSpan.FromSeconds(1)
        );
        await Task.Delay(4_000);

        using var browser = new HttpClient();
        using var answer = await browser.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Save_TakesAThousandFiles_SentAtOnce(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        using var browser = new HttpClient(
            new SocketsHttpHandler { MaxConnectionsPerServer = 250 }
        );
        await Task.WhenAll(
            Enumerable.Range(0, 1_000)
                .Select(_ =>
                    new PlantableSentFile<Poster>(
                        new Poster(Guid.NewGuid(), "Night"),
                        new byte[100_000],
                        storage,
                        browser
                    ).Plant(memory)
                )
        );

        Assert.Equal(
            1_000,
            await memory.Entities<Poster>()
                .Matching(poster => poster.Title == "Night")
                .CountAsync()
        );
    }
}
