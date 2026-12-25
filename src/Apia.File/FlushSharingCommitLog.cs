using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The given log, where callers that wait at the same time share one flush.</summary>
public sealed class FlushSharingCommitLog : CommitLogEnvelope
{
    /// <summary>The given log, whose flush waits for its turn at the guard.</summary>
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

    // A private constructor, so the state of the shared flush does not show in the public one.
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
                        sharedFlush[0] = Task.Run(() => NextFlush(guard, inner, turn, waiting));
                    }
                    return sharedFlush[0];
                }
            }
        )
    {
    }

    /// <summary>The flush for everyone who waits when it starts.</summary>
    private static Task<bool> NextFlush(IGuard guard, ICommitLog inner, object turn, StrongBox<bool> waiting) =>
        // It waits for its turn behind the commits that already wait, so one flush writes all their frames to the
        // disk.
        guard.Run(async () =>
        {
            // Whoever asks from now on may have appended after this flush started, and shares the next one.
            lock (turn)
                waiting.Value = false;
            await inner.Flush();
            return true;
        });
}
