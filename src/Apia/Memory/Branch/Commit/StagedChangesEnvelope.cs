namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="IStagedChanges"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StagedChangesEnvelope : IStagedChanges
{
    private readonly IStagedChanges inner;

    /// <summary>Answers as the one given.</summary>
    public StagedChangesEnvelope(IStagedChanges inner) => this.inner = inner;

    public Task<IReadOnlyCollection<Changed>> StaleReads() => inner.StaleReads();

    public IReadOnlyCollection<Changed> Writes() => inner.Writes();

    public IWriting Resolution() => inner.Resolution();
}
