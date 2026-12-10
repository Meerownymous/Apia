using OneOf;

namespace Apia.File;

/// <summary>Answers as the given <see cref="ICommitLog"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class CommitLogEnvelope : ICommitLog
{
    private readonly ICommitLog inner;

    /// <summary>Answers as the one given.</summary>
    public CommitLogEnvelope(ICommitLog inner) => this.inner = inner;

    public Task<LogState> State() => inner.State();

    public Task Append(LogState basis, IReadOnlyCollection<OneOf<SavedEntity, RemovedEntity>> changes, IReadOnlyCollection<string> waiting) => inner.Append(basis, changes, waiting);

    public Task<PendingMove> Successor(LogState basis, long sequence) => inner.Successor(basis, sequence);
}
