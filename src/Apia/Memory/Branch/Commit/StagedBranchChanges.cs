namespace Apia.Memory.Branch.Commit;

/// <summary>All the changes a branch staged, over every entity type it touched.</summary>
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

    public IReadOnlyCollection<Changed> Writes() =>
        changes.SelectMany(staged => staged.Writes())
            .ToList();

    public IWriting Resolution() =>
        new ResolvedBranchChanges(
            changes.Select(staged => staged.Resolution())
                .ToList()
        );
}
