using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// Comparing what a branch read against the given stores and writing its changes. Indivisible only as
/// far as the stores it is given are: a backend composes it inside whatever its medium offers to keep
/// another commit out of the gap.
/// </summary>
public sealed class StoreCommitStep(IStores stores) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var changes = new StagedBranchChanges(staged.Changes(stores));
        // Resolving every change before a store is touched is what makes the commit all or nothing: an
        // entity that cannot be identified throws here, before the first write.
        var resolved = changes.Resolution();
        var stale = await changes.StaleReads();
        if (stale.Count > 0)
            return new Stale(stale);
        await resolved.Write();
        return new Committed();
    }
}
