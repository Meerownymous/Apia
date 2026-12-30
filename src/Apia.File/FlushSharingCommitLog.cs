using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Commit log that does one flush for all callers waiting for it.</summary>
public sealed class FlushSharingCommitLog : CommitLogEnvelope
{
    /// <summary>Commit log that waits for its turn at the guard before it flushes.</summary>
    public FlushSharingCommitLog(IGuard guard, ICommitLog inner)
        : this(
            guard,
            inner,
            new object(),
            [Task.CompletedTask],
            new StrongBox<bool>()
        )
    {
    }

    private FlushSharingCommitLog(
        IGuard guard, ICommitLog inner, object turn, Task[] sharedFlush, StrongBox<bool> waiting
    )
        : base(
            inner,
            () =>
            {
                lock (turn)
                {
                    if (!waiting.Value)
                    {
                        waiting.Value = true;
                        sharedFlush[0] = Task.Run(() => FlushInTurn(guard, inner, turn, waiting));
                    }
                    return sharedFlush[0];
                }
            }
        )
    {
    }

    private static Task<bool> FlushInTurn(IGuard guard, ICommitLog inner, object turn, StrongBox<bool> waiting) =>
        guard.Run(async () =>
        {
            StopSharingStartedFlush(turn, waiting);
            await inner.Flush();
            return true;
        });

    private static void StopSharingStartedFlush(object turn, StrongBox<bool> waiting)
    {
        lock (turn)
            waiting.Value = false;
    }
}
