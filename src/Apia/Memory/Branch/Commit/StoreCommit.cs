using System.Data;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit into the given stores, which raises the count of each entity it writes and answers Stale where a store refuses the write.</summary>
public sealed class StoreCommit(IStores stores, ICommitCounts counts)
    : CommitEnvelope(async staged =>
    {
        var changes = staged.Changes(stores);
        // Named first, so an unidentifiable entity throws before the first write.
        var writes = changes.Writes();
        OneOf<Committed, Stale> outcome;
        try
        {
            await changes.Apply();
            // Raised in the step that writes, so the count moves with the writes.
            await counts.Raise(
                CountedEntities(writes)
            );
            outcome = new Committed(writes);
        }
        catch (DBConcurrencyException)
        {
            outcome = new Stale(await changes.StaleReads());
        }
        return outcome;
    })
{
    /// <summary>The entities whose counts the changes raise: each one they name once, revisions left out.</summary>
    // A revision is written by every commit that writes its entity, so its count would repeat the entity's.
    private static IReadOnlyCollection<Type> CountedEntities(IEnumerable<Changed> changes) =>
        changes.Select(change => change.Entity)
            .Where(entity =>
                !new IsRevision(entity)
                    .Holds()
            ).Distinct()
            .ToList();
}
