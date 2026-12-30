using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Commit made of a function.</summary>
public abstract class CommitEnvelope(Func<IStagings, Task<OneOf<Committed, Stale>>> stagingsAsOutcome) : ICommit
{
    /// <summary>Commit that behaves like the given one.</summary>
    public CommitEnvelope(ICommit inner) : this(inner.Write) { }

    public Task<OneOf<Committed, Stale>> Write(IStagings staged) => stagingsAsOutcome(staged);
}
