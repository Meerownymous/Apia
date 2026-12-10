using System.Data;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit into the given stores: one that refuses its write makes the outcome Stale, naming every read that moved.</summary>
public sealed class StoreCommit(IStores stores)
    : CommitEnvelope(async staged =>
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
