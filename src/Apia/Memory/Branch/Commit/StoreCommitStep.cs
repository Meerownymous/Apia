using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step over the given stores, as indivisible as those stores make it; backends decorate it with their
/// turn.
/// </summary>
public sealed class StoreCommitStep(IStores stores) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var changes = new StagedBranchChanges(staged.Changes(stores));
        // Resolving every change first makes an unidentifiable entity throw before the first write.
        var resolved = changes.Resolution();
        var stale = await changes.StaleReads();
        if (stale.Count > 0)
            return new Stale(stale);
        await resolved.Write();
        return new Committed();
    }
}
