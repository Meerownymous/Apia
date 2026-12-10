using System.Data;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step over the given stores, whose writing stands on the branch's reads: a store that refuses it
/// makes the outcome Stale, naming every read that moved. Backends decorate it with their turn and publish the
/// writing of a Committed outcome only.
/// </summary>
public sealed class StoreCommitStep(IStores stores)
    : CommitStepEnvelope(async staged =>
    {
        var changes = staged.Changes(stores);
        // Named first, so an unidentifiable entity throws before the first write.
        var writes = changes.Writes();
        OneOf<Committed, Stale> outcome;
        try
        {
            await changes.Apply();
            outcome = new Committed(writes);
        }
        catch (DBConcurrencyException)
        {
            outcome = new Stale(await changes.StaleReads());
        }
        return outcome;
    });
