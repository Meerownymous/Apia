using OneOf;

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

    public async Task<OneOf<Committed, Stale>> Outcome()
    {
        // Every type is staged and asked, so that the outcome names all of what changed.
        var stale = new List<Changed>();
        foreach (var staged in changes)
            stale.AddRange(Moved(await staged.Outcome()));
        return stale.Count > 0 ? new Stale(stale) : new Committed();
    }

    private static IReadOnlyCollection<Changed> Moved(OneOf<Committed, Stale> outcome)
        => outcome.Match(_ => Array.Empty<Changed>(), stale => stale.Changes);
}
