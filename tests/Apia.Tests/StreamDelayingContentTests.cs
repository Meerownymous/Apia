using Apia.Memory.Blobs;
using Apia.Ram;
using Xunit;

namespace Apia.Tests;

public sealed class StreamDelayingContentTests
{
    [Fact]
    public async Task Stream_IsHandedOut_OnceTheWorkHasRun()
    {
        var worked = false;
        await new StreamDelayingContent(
            new GivenContent(new MemoryStream([1, 2, 3])),
            () =>
            {
                worked = true;
                return Task.CompletedTask;
            }
        ).RawData();

        Assert.True(worked);
    }

    [Fact]
    public async Task WriteTo_Writes_OnceTheWorkHasRun()
    {
        var worked = false;
        await new StreamDelayingContent(
            new GivenContent(new MemoryStream([1, 2, 3])),
            () =>
            {
                worked = true;
                return Task.CompletedTask;
            }
        ).WriteTo(new RamContents(), Guid.NewGuid());

        Assert.True(worked);
    }
}
