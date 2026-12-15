using System.Runtime.CompilerServices;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>The given log, whose callers that wait for a flush together share one, run in a turn of the guard.</summary>
public sealed class FlushSharingCommitLog(IGuard guard, ICommitLog inner) : ICommitLog
{
    private readonly object turn = new();
    private readonly StrongBox<Task> sharedFlush = new(Task.CompletedTask);
    private readonly StrongBox<bool> waiting = new();

    public Task<LogState> State() => inner.State();

    public Task Append(
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    ) =>
        inner.Append(basis, changes, waitingSteps);

    public Task Flush()
    {
        lock (turn)
        {
            if (!waiting.Value)
            {
                waiting.Value = true;
                sharedFlush.Value = Task.Run(NextFlush);
            }
            return sharedFlush.Value;
        }
    }

    public Task<PendingMove> Successor(LogState basis, long sequence) => inner.Successor(basis, sequence);

    // The flush queues for its turn behind the commits that wait there, so one flush puts all their frames on the disk.
    private Task<bool> NextFlush() =>
        guard.Run(async () =>
        {
            // Whoever asks from here on may have appended behind this flush and shares the next one.
            lock (turn)
                waiting.Value = false;
            await inner.Flush();
            return true;
        });
}
