namespace Apia.Memory.Branch.Commit;

/// <summary>
/// Everything a branch staged, across every entity type it touched, as one set of changes; asking it names all
/// of what moved.
/// </summary>
public sealed class StagedBranchChanges(IReadOnlyCollection<IStagedChanges> changes) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // Every type is asked, so that the outcome names all of what changed.
        var stale = new List<Changed>();
        foreach (var staged in changes)
            stale.AddRange(await staged.StaleReads());
        return stale;
    }

    public IWriting Resolution()
        => new ResolvedBranchChanges(changes.Select(staged => staged.Resolution()).ToList());
}
