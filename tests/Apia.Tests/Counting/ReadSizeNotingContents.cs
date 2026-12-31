using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>Contents that note how many bytes each read of raw data asks for.</summary>
public sealed class ReadSizeNotingContents(IContents inner, List<int> asked)
    : ContentsEnvelope(
        inner.Write,
        async location =>
            new ReadSizeNotingStream(
                await Bytes(inner, location),
                asked
            ),
        inner.Upload,
        inner.Remove
    )
{
    private static async Task<byte[]> Bytes(IContents contents, Guid location)
    {
        await using var source = await contents.Stream(location);
        using var copy = new MemoryStream();
        await source.CopyToAsync(copy);
        return copy.ToArray();
    }
}
