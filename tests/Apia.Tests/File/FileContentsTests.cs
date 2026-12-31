using Apia.File;
using Apia.Memory.Blobs;
using Xunit;

namespace Apia.Tests.File;

public sealed class FileContentsTests
{
    [Fact]
    public async Task Upload_Complete_Completes_WhenManyServersCallItAtOnce()
    {
        var contents = new FileContents(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        );
        var locations = Enumerable.Range(0, 100)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        var size = new AwaitedSize(3, 5_500_000);
        await Task.WhenAll(
            locations.Select(async location =>
            {
                var upload = contents.Upload(location, size);
                await upload.Begin();
                await upload.WritePart(0, new MemoryStream([1, 2, 3]));
            })
        );

        await Parallel.ForEachAsync(
            locations.SelectMany(location => Enumerable.Repeat(location, 8)),
            new ParallelOptions { MaxDegreeOfParallelism = 16 },
            async (location, _) =>
                await contents.Upload(location, size)
                    .Complete()
        );
    }
}
