using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The given store, whose first read notes every revision of its entity as read in the staging.</summary>
public sealed class RevisionNotingStore<T> : StoreEnvelope<T>
{
    /// <summary>The given store, noting the revisions.</summary>
    public RevisionNotingStore(IStore<T> inner, IStore<Revision<T>> revisions, IStaging<Revision<T>> staging)
        : this(
            inner,
            new Lazy<Task>(() => RevisionNoting(revisions, staging))
        )
    {
    }

    // A revision noted ahead of the read is older than whatever a commit writes meanwhile.
    private RevisionNotingStore(IStore<T> inner, Lazy<Task> revisionNoting)
        : base(
            async id =>
            {
                await revisionNoting.Value;
                return await inner.Entity(id);
            },
            inner.Versions,
            () => Begun(revisionNoting, inner.All()),
            conditions =>
                Begun(
                    revisionNoting,
                    inner.Matching(conditions)
                ),
            inner.Write
        )
    {
    }

    /// <summary>The entities, begun once the revisions are noted.</summary>
    private static async IAsyncEnumerable<T> Begun(Lazy<Task> revisionNoting, IAsyncEnumerable<T> entities)
    {
        await revisionNoting.Value;
        await foreach (var entity in entities)
            yield return entity;
    }

    /// <summary>The noting of every revision the store holds or lacks.</summary>
    private static async Task RevisionNoting(IStore<Revision<T>> revisions, IStaging<Revision<T>> staging)
    {
        var entities = staging.Entities(
            new RevisionStore<T>(revisions)
        );
        foreach (var id in new RevisionIds())
            await entities.Entity(id);
    }
}
