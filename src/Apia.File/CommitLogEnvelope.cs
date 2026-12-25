using OneOf;

namespace Apia.File;

/// <summary>A commit log made of the given functions.</summary>
public abstract class CommitLogEnvelope(
    Func<Task<LogState>> state,
    Func<LogState, IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>>, IReadOnlyCollection<string>, Task> append,
    Func<Task> flush,
    Func<LogState, long, Task<PendingMove>> successor
)
    : ICommitLog
{
    /// <summary>The commit log that behaves as the given one.</summary>
    public CommitLogEnvelope(ICommitLog inner) : this(inner, inner.Flush) { }

    /// <summary>The given commit log, which the function flushes.</summary>
    public CommitLogEnvelope(ICommitLog inner, Func<Task> flush) : this(inner.State, inner.Append, flush, inner.Successor) { }

    public Task<LogState> State() => state();

    public Task Append(LogState basis, IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes, IReadOnlyCollection<string> waitingSteps) => append(basis, changes, waitingSteps);

    public Task Flush() => flush();

    public Task<PendingMove> Successor(LogState basis, long sequence) => successor(basis, sequence);
}
