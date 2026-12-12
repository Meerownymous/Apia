using ResourcePlanning.UseCases;
using Xunit;

namespace ResourcePlanning.Tests.UseCases;

public sealed class UnrefusedAnswerTests
{
    [Fact]
    public async Task Then_GivesTheOutcomeOfTheAction() =>
        Assert.Equal(
            "done",
            await new UnrefusedAnswer<string>()
                .Then(() => Task.FromResult("done"))
        );

    [Fact]
    public async Task Require_AnswersWithTheRefusal_WhereTheRequirementFails() =>
        Assert.Equal(
            "refused",
            await new UnrefusedAnswer<string>()
                .Require(false, () => "refused")
                .Then(() => Task.FromResult("done"))
        );

    [Fact]
    public async Task Require_LeavesTheAction_WhereTheRequirementHolds() =>
        Assert.Equal(
            "done",
            await new UnrefusedAnswer<string>()
                .Require(true, () => "refused")
                .Then(() => Task.FromResult("done"))
        );
}
