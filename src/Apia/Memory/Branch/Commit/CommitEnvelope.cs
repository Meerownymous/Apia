using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit that the given function carries out.</summary>
public abstract class CommitEnvelope(Func<IStagings, Task<OneOf<Committed, Stale>>> stagingsAsOutcome) : ICommit
{
    /// <summary>The commit that behaves as the given one.</summary>
    public CommitEnvelope(ICommit inner) : this(inner.Write) { }

    public Task<OneOf<Committed, Stale>> Write(IStagings staged) => stagingsAsOutcome(staged);
}
