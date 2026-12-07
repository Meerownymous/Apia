using Xunit;

namespace Apia.Tests;

public sealed class OutcomeSmartsTests
{
    [Fact]
    public async Task Then_HoldsTheNextStepBackUntilTheFirstIsDone()
    {
        var first = new TaskCompletionSource();
        var taken = new List<string>();

        var chained = first.Task.Then(() => Task.Run(() => taken.Add("next")));
        taken.Add("first");
        first.SetResult();
        await chained;

        Assert.Equal(["first", "next"], taken);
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
        var taken = new List<string>();

        await Record.ExceptionAsync(() =>
            Task.FromException(new InvalidOperationException())
                .Then(() => Task.Run(() => taken.Add("next")))
        );

        Assert.Empty(taken);
    }
}
