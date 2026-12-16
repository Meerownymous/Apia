namespace Apia.Memory.Branch.Commit;

/// <summary>Staged changes that answer as the given functions do.</summary>
public abstract class StagedChangesEnvelope(
    Func<Task<IReadOnlyCollection<Changed>>> staleReads,
    Func<IReadOnlyCollection<Changed>> writes,
    Func<Task> apply
)
    : IStagedChanges
{
    /// <summary>The staged changes that answer as the ones given.</summary>
    public StagedChangesEnvelope(IStagedChanges inner) : this(inner.StaleReads, inner.Writes, inner.Apply) { }

    public Task<IReadOnlyCollection<Changed>> StaleReads() => staleReads();

    public IReadOnlyCollection<Changed> Writes() => writes();

    public Task Apply() => apply();
}
