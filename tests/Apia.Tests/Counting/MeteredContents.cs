using Apia.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, handing out raw data through a stream that records how many bytes each read asked for.</summary>
public sealed class MeteredContents(IContents inner, List<int> asked) : IContents
{
    public Task Write(Guid location, Stream raw) => inner.Write(location, raw);

    public async Task<Stream> Content(Guid location) =>
        new RecordedStream(
            await Bytes(location),
            asked
        );

    public Task Remove(IReadOnlyCollection<Guid> locations) => inner.Remove(locations);

    private async Task<byte[]> Bytes(Guid location)
    {
        await using var source = await inner.Content(location);
        using var copy = new MemoryStream();
        await source.CopyToAsync(copy);
        return copy.ToArray();
    }
}
