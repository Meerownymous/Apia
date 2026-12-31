using Apia.Memory.Blobs;
using Apia.Tests.Counting;
using Xunit;

namespace Apia.Tests.Storages;

public sealed class StorageContentsTests
{
    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Stream_GivesRawData_LargerThanAPart(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await contents.Write(location, new MemoryStream(raw));

        await using var stored = await contents.Stream(location);
        var copy = new MemoryStream();
        await stored.CopyToAsync(copy);
        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Write_ReadsNoMoreThanAPartAtOnce(IStorage storage)
    {
        var askedCounts = new List<int>();
        await storage.Contents()
            .Write(
                Guid.NewGuid(),
                new ReadSizeNotingStream(new byte[12_000_000], askedCounts)
            );

        Assert.InRange(askedCounts.Max(), 1, 5 * 1024 * 1024);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Upload_WritePart_ReadsSmallChunks(IStorage storage)
    {
        var askedCounts = new List<int>();
        var upload = storage.Contents()
            .Upload(
                Guid.NewGuid(),
                new AwaitedSize(1_000_000, 5_500_000)
            );
        await upload.Begin();
        await upload.WritePart(
            0,
            new ReadSizeNotingStream(new byte[1_000_000], askedCounts)
        );

        Assert.InRange(askedCounts.Max(), 1, 131_072);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Remove_DropsThePartsOfAnOpenUpload(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        var upload = contents.Upload(
            location,
            new AwaitedSize(3, 5_500_000)
        );
        await upload.Begin();
        await upload.WritePart(0, new MemoryStream([1, 2, 3]));
        await contents.Remove([location]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => upload.Complete());
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Remove_RemovesMoreLocationsThanOneRequestTakes(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        await contents.Write(location, new MemoryStream([1, 2, 3]));
        await contents.Remove(
            Enumerable.Range(0, 1_100)
                .Select(_ => Guid.NewGuid())
                .Append(location)
                .ToArray()
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() => contents.Stream(location));
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Upload_Complete_Completes_WhenManyServersCallItAtOnce(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        var size = new AwaitedSize(3, 5_500_000);
        await contents.Upload(location, size)
            .Begin();
        await contents.Upload(location, size)
            .WritePart(0, new MemoryStream([1, 2, 3]));

        await Task.WhenAll(
            Enumerable.Range(0, 8)
                .Select(_ =>
                    Task.Run(() =>
                        contents.Upload(location, size)
                            .Complete()
                    )
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Upload_Complete_Completes_WhenManyServersCompleteEmptyRawData(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        var size = new AwaitedSize(0, 5_500_000);
        await contents.Upload(location, size)
            .Begin();

        await Task.WhenAll(
            Enumerable.Range(0, 8)
                .Select(_ =>
                    Task.Run(() =>
                        contents.Upload(location, size)
                            .Complete()
                    )
                )
        );
    }
}
