namespace Apia.Memory.Branch.Commit;

/// <summary>Staged changes that are checked, named and written by the given functions.</summary>
public abstract class StagedChangesEnvelope(
    Func<Task<IReadOnlyCollection<Changed>>> staleReads,
    Func<IReadOnlyCollection<Changed>> writes,
    Func<Task> apply
)
    : IStagedChanges
{
    /// <summary>The staged changes that behave as the given ones.</summary>
    public StagedChangesEnvelope(IStagedChanges inner) : this(inner.StaleReads, inner.Writes, inner.Apply) { }

    public Task<IReadOnlyCollection<Changed>> StaleReads() => staleReads();

    public IReadOnlyCollection<Changed> Writes() => writes();

    public Task Apply() => apply();
}
