using System.Data;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using OneOf;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Branch.Commit;

/// <summary>A commit into the given stores, which answers Stale where a store refuses the write.</summary>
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
                RevisedEntities(writes)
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
    /// <summary>The entities whose counts the changes raise: each one once for every revision of it they renew.</summary>
    private static IReadOnlyCollection<Type> RevisedEntities(IEnumerable<Changed> changes) =>
        // Each commit renews one revision of every entity it writes, so the commits of a bundle each raise the count.
        changes.Select(change => change.Entity)
            .Where(entity =>
                new IsRevision(entity)
                    .Holds()
            ).Select(revision => revision.GetGenericArguments()[0])
            .ToList();
}
