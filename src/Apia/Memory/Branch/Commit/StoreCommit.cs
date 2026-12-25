using System.Data;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit into the given stores, which is Stale if a store refuses the write.</summary>
public sealed class StoreCommit(IStores stores)
    : CommitEnvelope(async staged =>
    {
        var changes = staged.Changes(stores);
        // The writes are named first, so an entity without a usable id throws before anything is written.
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
