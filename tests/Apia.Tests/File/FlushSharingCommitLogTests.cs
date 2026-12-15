using System.Runtime.CompilerServices;
using Apia.File;
using Apia.Memory.Store;
using OneOf;
using Xunit;

namespace Apia.Tests.File;

public sealed class FlushSharingCommitLogTests
{
    [Fact]
    public async Task Flush_SharesOneFlushAmongCallersThatWaitTogether()
    {
        var flushes = new StrongBox<int>();
        var firstFlushLeaves = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstFlushRuns = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var log = new FlushSharingCommitLog(
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new FlushCountingLog(flushes, firstFlushRuns, firstFlushLeaves)
        );
        var runningFlush = log.Flush();
        await firstFlushRuns.Task;
        var waitingFlushes = Enumerable.Range(0, 8)
            .Select(_ => log.Flush())
            .ToArray();
        firstFlushLeaves.SetResult();
        await Task.WhenAll(
            waitingFlushes.Append(runningFlush)
        );
        Assert.Equal(2, flushes.Value);
    }

    [Fact]
    public async Task Flush_FlushesAgain_ForACallerThatComesWhileOneRuns()
    {
        var flushes = new StrongBox<int>();
        var firstFlushLeaves = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstFlushRuns = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var log = new FlushSharingCommitLog(
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new FlushCountingLog(flushes, firstFlushRuns, firstFlushLeaves)
        );
        var runningFlush = log.Flush();
        await firstFlushRuns.Task;
        var laterFlush = log.Flush();
        firstFlushLeaves.SetResult();
        await runningFlush;
        await laterFlush;
        Assert.Equal(2, flushes.Value);
    }

    /// <summary>A log that counts its flushes, the first one waiting until it is let go.</summary>
    private sealed class FlushCountingLog(StrongBox<int> flushes, TaskCompletionSource firstRuns, TaskCompletionSource firstLeaves)
        : ICommitLog
    {
        public Task<LogState> State() => throw new NotSupportedException();

        public Task Append(
            LogState basis,
            IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
            IReadOnlyCollection<string> waitingSteps
        ) =>
            throw new NotSupportedException();

        public async Task Flush()
        {
            if (Interlocked.Increment(ref flushes.Value) == 1)
            {
                firstRuns.SetResult();
                await firstLeaves.Task;
            }
        }

        public Task<PendingMove> Successor(LogState basis, long sequence) => throw new NotSupportedException();
    }
}
