namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="IStagedChanges"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StagedChangesEnvelope(IStagedChanges inner) : IStagedChanges
{
    public Task<IReadOnlyCollection<Changed>> StaleReads() => inner.StaleReads();

    public IReadOnlyCollection<Changed> Writes() => inner.Writes();

    public Task Apply() => inner.Apply();
}
