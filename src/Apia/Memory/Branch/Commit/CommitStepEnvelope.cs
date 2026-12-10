using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="ICommitStep"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class CommitStepEnvelope : ICommitStep
{
    private readonly Func<IStagings, Task<OneOf<Committed, Stale>>> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public CommitStepEnvelope(Func<IStagings, Task<OneOf<Committed, Stale>>> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public CommitStepEnvelope(ICommitStep inner) : this(inner.Outcome) { }

    public Task<OneOf<Committed, Stale>> Outcome(IStagings staged) => inner(staged);
}
