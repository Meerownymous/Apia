using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The given log, whose callers that wait for a flush together share one, run in a turn of the guard.</summary>
public sealed class FlushSharingCommitLog : CommitLogEnvelope
{
    /// <summary>The given log, flushed in turns of the guard.</summary>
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

    // Keeps the state of the shared flush out of the public constructor.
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

    /// <summary>The flush for everyone who waits as it begins.</summary>
    // It queues for its turn behind the commits that wait there, so one flush puts all their frames on the disk.
    private static Task<bool> NextFlush(IGuard guard, ICommitLog inner, object turn, StrongBox<bool> waiting) =>
        guard.Run(async () =>
        {
            // Whoever asks from here on may have appended behind this flush and shares the next one.
            lock (turn)
                waiting.Value = false;
            await inner.Flush();
            return true;
        });
}
