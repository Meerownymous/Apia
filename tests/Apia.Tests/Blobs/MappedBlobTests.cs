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
        var raw = new MemoryStream([1, 2, 3]);

        Assert.Same(
            raw,
            await new MappedBlob<Poster, string>(
                new AsBlob<Poster>(
                    new Poster(Guid.NewGuid(), "Night"),
                    new GivenContent(raw)
                ),
                poster => poster.Title
            ).Stream()
        );
    }

    [Fact]
    public void Smart_MapsTheDetails() =>
        Assert.Equal(
            "Night",
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(Stream.Null)
            ).MappedBlob(poster => poster.Title)
                .Details()
        );
}
