using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Commit log whose waiting callers share one flush.</summary>
public sealed class FlushSharingCommitLog : CommitLogEnvelope
{
    /// <summary>Commit log whose flush waits for its turn at the guard.</summary>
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
