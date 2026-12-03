namespace Apia.Memory.Branch.Commit;

/// <summary>
/// Everything a branch staged, across every entity type it touched, as one set of changes. A commit
/// step is handed the branch whole rather than one type at a time, which is what lets it compare and
/// write every type as a single step.
/// </summary>
public sealed class StagedBranchChanges(IReadOnlyCollection<IStagedChanges> changes) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // Every type is asked, so that the outcome names all of what changed rather than the first
        // type that noticed.
        var stale = new List<Changed>();
        foreach (var staged in changes)
            stale.AddRange(await staged.StaleReads());
        return stale;
    }

    public IWriting Resolution()
        => new ResolvedBranchChanges(changes.Select(staged => staged.Resolution()).ToList());
}
