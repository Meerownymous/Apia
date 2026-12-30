using System.Data;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Commit that writes into stores and is Stale if a store refuses the write.</summary>
public sealed class StoreCommit(IStores stores)
    : CommitEnvelope(async staged =>
    {
        var changes = staged.Changes(stores);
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
