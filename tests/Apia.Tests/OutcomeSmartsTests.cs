using OneOf;
using Xunit;

namespace Apia.Tests;

public sealed class OutcomeSmartsTests
{
    [Fact]
    public async Task Then_HoldsTheNextStepBackUntilTheFirstIsDone()
    {
        var first = new TaskCompletionSource();
        var steps = new List<string>();

        var chainedTask = first.Task.Then(() => Task.Run(() => steps.Add("next")));
        steps.Add("first");
        first.SetResult();
        await chainedTask;

        Assert.Equal(["first", "next"], steps);
    }

    [Fact]
    public async Task Then_GivesTheOutcomeOfTheNextStep() =>
        Assert.Equal(
            "committed",
            await Task.CompletedTask.Then(() => Task.FromResult("committed"))
        );

    [Fact]
    public async Task Then_LeavesTheNextStepUntaken_WhereTheFirstFails()
    {
        var steps = new List<string>();

        await Record.ExceptionAsync(() =>
            Task.FromException(new InvalidOperationException())
                .Then(() => Task.Run(() => steps.Add("next")))
        );

        Assert.Empty(steps);
    }

    [Fact]
    public async Task Match_AnswersTheFifthCase_OfAnOutcomeOfFive() =>
        Assert.Equal(
            "fifth",
            await Task.FromResult<OneOf<int, string, bool, double, char>>('x')
                .Match(_ => "first", _ => "second", _ => "third", _ => "fourth", _ => "fifth")
        );
}
