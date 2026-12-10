using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit that answers as the given function does.</summary>
public abstract class CommitEnvelope(Func<IStagings, Task<OneOf<Committed, Stale>>> stagingsAsOutcome) : ICommit
{
    /// <summary>The commit that answers as the one given.</summary>
    public CommitEnvelope(ICommit inner) : this(inner.Outcome) { }

    public Task<OneOf<Committed, Stale>> Outcome(IStagings staged) => stagingsAsOutcome(staged);
}
