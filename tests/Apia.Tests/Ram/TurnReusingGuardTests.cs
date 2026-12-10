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
}
