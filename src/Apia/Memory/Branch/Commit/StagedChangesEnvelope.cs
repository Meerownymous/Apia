namespace Apia.Memory.Branch.Commit;

/// <summary>Staged changes that answer as the ones given.</summary>
public abstract class StagedChangesEnvelope(IStagedChanges inner) : IStagedChanges
{
    public Task<IReadOnlyCollection<Changed>> StaleReads() => inner.StaleReads();

    public IReadOnlyCollection<Changed> Writes() => inner.Writes();

    public Task Apply() => inner.Apply();
}
