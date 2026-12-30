using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Store that marks the revisions of its entity as read before its first read.</summary>
public sealed class RevisionNotingStore<T> : StoreEnvelope<T>
{
    public RevisionNotingStore(IStore<T> inner, IStore<Revision<T>> revisions, IStaging<Revision<T>> staging)
        : this(
            inner,
            new Lazy<Task>(() => NoteAllRevisions(revisions, staging))
        )
    {
    }

    // The revisions are noted before the read, so they show every commit that writes during the read.
    private RevisionNotingStore(IStore<T> inner, Lazy<Task> revisionNoting)
        : base(
            async id =>
            {
                await revisionNoting.Value;
                return await inner.Entity(id);
            },
            inner.Versions,
            () => EntitiesAfterNoting(revisionNoting, inner.All()),
            conditions =>
                EntitiesAfterNoting(
                    revisionNoting,
                    inner.Matching(conditions)
                ),
            inner.Write
        )
    {
    }

    private static async IAsyncEnumerable<T> EntitiesAfterNoting(Lazy<Task> revisionNoting, IAsyncEnumerable<T> entities)
    {
        await revisionNoting.Value;
        await foreach (var entity in entities)
            yield return entity;
    }

    private static async Task NoteAllRevisions(IStore<Revision<T>> revisions, IStaging<Revision<T>> staging)
    {
        var entities = staging.Entities(new RevisionStore<T>(revisions));
        foreach (var id in new RevisionIds())
            await entities.Entity(id);
    }
}
