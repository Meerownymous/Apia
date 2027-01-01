using Apia.Memory.Blobs;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Blobs;

public sealed class MappedBlobTests
{
    [Fact]
    public void Details_AreMapped() =>
        Assert.Equal(
            "Night",
            new MappedBlob<Poster, string>(
                new AsBlob<Poster>(
                    new Poster(Guid.NewGuid(), "Night"),
                    new GivenContent(Stream.Null)
                ),
                poster => poster.Title
            ).Details()
        );

    [Fact]
    public async Task Stream_IsTheRawDataOfTheBlob()
    {
        await using var raw = await new MappedBlob<Poster, string>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(new MemoryStream([1, 2, 3]))
            ),
            poster => poster.Title
        ).RawData();
        var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [Fact]
    public void Smart_MapsTheDetails() =>
        Assert.Equal(
            "Night",
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(Stream.Null)
            ).Mapped(poster => poster.Title)
                .Details()
        );
}
