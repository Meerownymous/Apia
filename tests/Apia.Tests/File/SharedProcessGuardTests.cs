using Apia.File;
using Apia.Memory.Store;
using Xunit;

namespace Apia.Tests.File;

public sealed class SharedProcessGuardTests
{
    [Fact]
    public async Task Run_LetsTwoSharersWorkAtOnce()
    {
        var guard = new SharedProcessGuard(
            new SemaphoreSlim(1, 1),
            new SemaphoreSlim(1, 1)
        );
        var secondAtWork = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = guard.Run(async () =>
        {
            // The first one leaves only once the second one works beside it.
            await secondAtWork.Task;
            return 1;
        });
        Assert.Equal(
            2,
            (
                await Task.WhenAll(
                    first,
                    guard.Run(() =>
                    {
                        secondAtWork.SetResult();
                        return Task.FromResult(1);
                    })
                ).WaitAsync(
                    TimeSpan.FromSeconds(5)
                )
            ).Sum()
        );
    }

    [Fact]
    public async Task Run_KeepsASharerOut_WhileASoleHolderWorks()
    {
        var arrivals = new SemaphoreSlim(1, 1);
        var room = new SemaphoreSlim(1, 1);
        var order = new List<string>();
        var soleAtWork = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sole = new JoinedGuard(
            new ProcessGuard(arrivals),
            new ProcessGuard(room)
        ).Run(async () =>
        {
            soleAtWork.SetResult();
            await Task.Delay(100);
            order.Add("sole");
            return 0;
        });
        await soleAtWork.Task;
        await new SharedProcessGuard(arrivals, room)
            .Run(() =>
            {
                order.Add("sharer");
                return Task.FromResult(0);
            });
        await sole;
        Assert.Equal(["sole", "sharer"], order);
    }

    [Fact]
    public async Task Run_LetsAWaitingSoleHolderAhead_OfASharerThatArrivesAfterIt()
    {
        var arrivals = new SemaphoreSlim(1, 1);
        var room = new SemaphoreSlim(1, 1);
        var sharers = new SharedProcessGuard(arrivals, room);
        var order = new List<string>();
        var firstSharerLeaves = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstSharerAtWork = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstSharer = sharers.Run(async () =>
        {
            firstSharerAtWork.SetResult();
            await firstSharerLeaves.Task;
            return 0;
        });
        await firstSharerAtWork.Task;
        var sole = new JoinedGuard(
            new ProcessGuard(arrivals),
            new ProcessGuard(room)
        ).Run(() =>
        {
            order.Add("sole");
            return Task.FromResult(0);
        });
        // The sole holder has taken the arrivals by now and waits for the room.
        await Task.Delay(100);
        var laterSharer = sharers.Run(() =>
        {
            order.Add("sharer");
            return Task.FromResult(0);
        });
        firstSharerLeaves.SetResult();
        await Task.WhenAll(firstSharer, sole, laterSharer);
        Assert.Equal(["sole", "sharer"], order);
    }
}
