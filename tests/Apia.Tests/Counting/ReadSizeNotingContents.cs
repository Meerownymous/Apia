using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, noting how many bytes each read of their raw data asks for.</summary>
public sealed class ReadSizeNotingContents(IContents inner, List<int> asked) : IContents
{
    public Task Write(Guid location, Stream raw) => inner.Write(location, raw);

    public async Task<Stream> Stream(Guid location) =>
        new ReadSizeNotingStream(
            await Bytes(location),
            asked
        );

    public Task Remove(IReadOnlyCollection<Guid> locations) => inner.Remove(locations);

    private async Task<byte[]> Bytes(Guid location)
    {
        await using var source = await inner.Stream(location);
        using var copy = new MemoryStream();
        await source.CopyToAsync(copy);
        return copy.ToArray();
    }
}
