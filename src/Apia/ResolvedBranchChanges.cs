namespace Apia;

/// <summary>The resolved changes of a whole branch, written one entity type after another.</summary>
public sealed class ResolvedBranchChanges(IReadOnlyCollection<IResolvedChanges> resolved) : IResolvedChanges
{
    public async Task Write()
    {
        foreach (var changes in resolved)
            await changes.Write();
    }
}
