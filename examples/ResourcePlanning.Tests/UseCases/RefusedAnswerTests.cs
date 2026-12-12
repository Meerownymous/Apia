using ResourcePlanning.UseCases;
using Xunit;

namespace ResourcePlanning.Tests.UseCases;

public sealed class RefusedAnswerTests
{
    [Fact]
    public async Task Require_KeepsTheFirstRefusal() =>
        Assert.Equal(
            "first",
            await new RefusedAnswer<string>("first")
                .Require(false, () => "second")
                .Then(() => Task.FromResult("done"))
        );

    [Fact]
    public async Task Then_LeavesTheActionUnrun()
    {
        var runs = new List<string>();
        await new RefusedAnswer<string>("refused")
            .Then(() =>
            {
                runs.Add("ran");
                return Task.FromResult("done");
            });

        Assert.Empty(runs);
    }
}
