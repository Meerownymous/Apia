using System.Net;
using Apia.Memory.Blobs;
using Apia.Query;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Seeding;
using Xunit;

namespace Apia.Tests.Storages;

public sealed class BlobUrlsTests
{
    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Part_GivesAUrl_ThatTakesThePart(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        using var browser = new HttpClient();
        await new DirectPartSeed<Poster>(
            browser,
            storage.Urls(
                TimeSpan.FromMinutes(5)
            ),
            id,
            0,
            [1, 2, 3]
        ).Plant(memory);

        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        Assert.Equal(
            [0],
            await blob.ArrivedParts()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Part_GivesUrls_WhosePartsMakeTheWholeRawData(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), raw.Length, 5_500_000)
            .Plant(memory);
        using var browser = new HttpClient();
        var urls = storage.Urls(
            TimeSpan.FromMinutes(5)
        );
        await new Scenario(
            raw.Chunk(5_500_000)
                .Select((bytes, part) =>
                    new DirectPartSeed<Poster>(
                        browser,
                        urls,
                        id,
                        part,
                        bytes
                    )
                ).ToArray<IPlantable>()
        ).Plant(memory);
        await new CompletedBlobSeed<Poster>(id)
            .Plant(memory);

        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        var url = await urls.RawData(blob);
        Assert.Equal(
            raw,
            await browser.GetByteArrayAsync(url)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task ArrivedParts_LeavesOut_APartOfTheWrongSize_SentToItsUrl(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        using var browser = new HttpClient();
        await new DirectPartSeed<Poster>(
            browser,
            storage.Urls(
                TimeSpan.FromMinutes(5)
            ),
            id,
            0,
            [1, 2]
        ).Plant(memory);

        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        Assert.Empty(
            await blob.ArrivedParts()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Part_GivesAUrl_ThatExpires(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        var url = await storage.Urls(
            TimeSpan.FromSeconds(1)
        ).Part(blob, 0);
        await Task.Delay(4_000);

        using var browser = new HttpClient();
        using var answer = await browser.PutAsync(url, new ByteArrayContent([1, 2, 3]));
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task RawData_GivesAUrl_ThatExpires(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);
        var url = await storage.Urls(
            TimeSpan.FromSeconds(1)
        ).RawData(blob);
        await Task.Delay(4_000);

        using var browser = new HttpClient();
        using var answer = await browser.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Part_Throws_OnceTheRawDataIsComplete(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new BlobSeed<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            storage.Urls(
                TimeSpan.FromMinutes(5)
            ).Part(blob, 0)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task RawData_Throws_WhileTheUploadIsOpen(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .EntityOrThrow(id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            storage.Urls(
                TimeSpan.FromMinutes(5)
            ).RawData(blob)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Part_GivesUrls_ThatTakeAThousandUploadsAtOnce(IStorage storage)
    {
        var memory = new StorageMemories(new FreshRamMemories(), storage)
            .Memory(new EmptyWarps());
        var ids = Enumerable.Range(0, 1_000)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        await new Scenario(
            ids.Select(id => new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 100_000, 5_500_000))
                .ToArray<IPlantable>()
        ).Plant(memory);
        using var browser = new HttpClient(
            new SocketsHttpHandler { MaxConnectionsPerServer = 250 }
        );
        await Task.WhenAll(
            ids.Select(id =>
                new DirectPartSeed<Poster>(
                    browser,
                    storage.Urls(
                        TimeSpan.FromMinutes(5)
                    ),
                    id,
                    0,
                    new byte[100_000]
                ).Plant(memory)
            )
        );
        await new Scenario(
            ids.Select(id => new CompletedBlobSeed<Poster>(id))
                .ToArray<IPlantable>()
        ).Plant(memory);

        Assert.Empty(
            await memory.Entities<BlobUpload<Poster>>()
                .Matching(upload => upload.SizeBytes > 0)
                .ToListAsync()
        );
    }
}
