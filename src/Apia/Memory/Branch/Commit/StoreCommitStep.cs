using System.Data;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step over the given stores, whose writing stands on the branch's reads: a store that refuses it
/// makes the outcome Stale, naming every read that moved. Backends decorate it with their turn and publish the
/// writing of a Committed outcome only.
/// </summary>
public sealed class StoreCommitStep(IStores stores) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var changes = new StagedBranchChanges(
            staged.Changes(stores)
        );
        // Resolving every change first makes an unidentifiable entity throw before the first write.
        var resolved = changes.Resolution();
        OneOf<Committed, Stale> outcome;
        try
        {
            await resolved.Write();
            outcome = new Committed(changes.Writes());
        }
        catch (DBConcurrencyException)
        {
            outcome = new Stale(await changes.StaleReads());
        }
        return outcome;
    }
}
