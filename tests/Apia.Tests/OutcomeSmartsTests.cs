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
}
