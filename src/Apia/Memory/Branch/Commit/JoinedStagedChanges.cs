namespace Apia.Memory.Branch.Commit;

/// <summary>The given changes as one.</summary>
public sealed class JoinedStagedChanges(IReadOnlyCollection<IStagedChanges> changes) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // All of them are asked, so that the answer names all of what changed.
        var stale = new List<Changed>();
        foreach (var staged in changes)
            stale.AddRange(await staged.StaleReads());
        return stale;
    }

    public IReadOnlyCollection<Changed> Writes() =>
        changes.SelectMany(staged => staged.Writes())
            .ToList();

    public async Task Apply()
    {
        foreach (var staged in changes)
            await staged.Apply();
    }
}
