using OneOf;

namespace Apia.File;

/// <summary>A commit log that answers as the one given.</summary>
public abstract class CommitLogEnvelope(ICommitLog inner) : ICommitLog
{
    public Task<LogState> State() => inner.State();

    public Task Append(LogState basis, IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes, IReadOnlyCollection<string> waitingSteps) => inner.Append(basis, changes, waitingSteps);

    public Task Flush() => inner.Flush();

    public Task<PendingMove> Successor(LogState basis, long sequence) => inner.Successor(basis, sequence);
}
