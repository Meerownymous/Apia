using OneOf;

namespace Apia.File;

/// <summary>A commit log that answers as the one given, flushed by the given function.</summary>
public abstract class CommitLogEnvelope(ICommitLog inner, Func<Task> flush) : ICommitLog
{
    /// <summary>The commit log that answers as the one given.</summary>
    public CommitLogEnvelope(ICommitLog inner) : this(inner, inner.Flush) { }

    public Task<LogState> State() => inner.State();

    public Task Append(LogState basis, IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes, IReadOnlyCollection<string> waitingSteps) => inner.Append(basis, changes, waitingSteps);

    public Task Flush() => flush();

    public Task<PendingMove> Successor(LogState basis, long sequence) => inner.Successor(basis, sequence);
}
