using Apia.Memory.Blobs;
using Apia.Tests.Counting;
using Xunit;

namespace Apia.Tests.Storages;

public sealed class StorageContentsTests
{
    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Stream_GivesRawDataToAnotherServer_LargerThanAPart(IStorage storage)
    {
        var location = Guid.NewGuid();
        var raw = new byte[12_000_000];
        Random.Shared.NextBytes(raw);
        await storage.Contents()
            .Write(location, new MemoryStream(raw));

        await using var stored = await storage.Contents()
            .RawData(location);
        var copy = new MemoryStream();
        await stored.CopyToAsync(copy);
        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Stream_GivesRawData_AsLongAsOnePart(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        await contents.Write(location, new MemoryStream(new byte[5 * 1024 * 1024]));

        await using var stored = await contents.RawData(location);
        Assert.Equal(5 * 1024 * 1024, stored.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Stream_Throws_WhenTheRawDataBrokeOffWhileItWasWritten(IStorage storage)
    {
        var contents = storage.Contents();
        var location = Guid.NewGuid();
        await Record.ExceptionAsync(() =>
            contents.Write(
                location,
                new RangeVerifyingStream(new MemoryStream(new byte[12_000_000]), 0, 11_000_000)
            )
        );

        await Assert.ThrowsAsync<MissingRawDataException>(() => contents.RawData(location));
    }

    [SkippableTheory]
    [ClassData(typeof(StorageBundle))]
    public async Task Contents_Write_ReadsTheRawDataInBoundedChunks(IStorage storage)
    {
        var askedCounts = new List<int>();
        await storage.Contents()
            .Write(
                Guid.NewGuid(),
                new ReadSizeNotingStream(new byte[12_000_000], askedCounts)
            );

        Assert.InRange(askedCounts.Max(), 1, 131_072);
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

        await Assert.ThrowsAsync<MissingRawDataException>(() => contents.RawData(location));
    }
}
