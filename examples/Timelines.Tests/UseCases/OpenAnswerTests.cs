using Timelines.UseCases;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class OpenAnswerTests
{
    [Fact]
    public async Task Then_GivesTheOutcomeOfTheAction() =>
        Assert.Equal(
            "done",
            await new OpenAnswer<string>()
                .Then(() => Task.FromResult("done"))
        );

    [Fact]
    public async Task Require_AnswersWithTheRefusal_WhereTheRequirementFails() =>
        Assert.Equal(
            "refused",
            await new OpenAnswer<string>()
                .Require(false, () => "refused")
                .Then(() => Task.FromResult("done"))
        );

    [Fact]
    public async Task Require_LeavesTheAction_WhereTheRequirementHolds() =>
        Assert.Equal(
            "done",
            await new OpenAnswer<string>()
                .Require(true, () => "refused")
                .Then(() => Task.FromResult("done"))
        );
}
