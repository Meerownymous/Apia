using Apia.Memory.Store;
using Apia.Ram;
using Xunit;

namespace Apia.Tests.Ram;

/// <summary>A guard that runs work started within a turn on that turn.</summary>
public sealed class TurnReusingGuardTests
{
    [Fact]
    public async Task Run_RunsNestedWork_WhileTheOuterWorkHoldsTheOnlyTurn()
    {
        var guard = new TurnReusingGuard(
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            )
        );

        Assert.Equal(
            "nested",
            await guard
                .Run(() =>
                    guard.Run(() => Task.FromResult("nested"))
                )
                .WaitAsync(
                    TimeSpan.FromSeconds(5)
                )
        );
    }

    [Fact]
    public async Task Run_LetsOtherWorkWait_WhileTheTurnIsHeld()
    {
        var guard = new TurnReusingGuard(
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            )
        );
        var order = new List<string>();
        var release = new TaskCompletionSource();
        var first = guard.Run(async () =>
        {
            await release.Task;
            order.Add("first");
            return 1;
        });
        var second = guard.Run(() =>
        {
            order.Add("second");
            return Task.FromResult(2);
        });
        release.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(["first", "second"], order);
    }

    [Fact]
    public async Task Run_TakesATurn_ForWorkThatOutlivesTheTurnItWasStartedIn()
    {
        var guard = new TurnReusingGuard(
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            )
        );
        var order = new List<string>();
        var afterTurn = new TaskCompletionSource();
        var leftover = Task.CompletedTask;
        await guard.Run(() =>
        {
            leftover = Task.Run(async () =>
            {
                await afterTurn.Task;
                await guard.Run(() =>
                {
                    order.Add("leftover");
                    return Task.FromResult(1);
                });
            });
            return Task.FromResult(0);
        });
        await guard.Run(async () =>
        {
            afterTurn.SetResult();
            await Task.Delay(200);
            order.Add("second");
            return 2;
        });
        await leftover;

        Assert.Equal(["second", "leftover"], order);
    }
}
