using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The given store, which notes the revisions of its entity as read before the first read.</summary>
public sealed class RevisionNotingStore<T> : StoreEnvelope<T>
{
    /// <summary>The given store, which notes the revisions in the staging.</summary>
    public RevisionNotingStore(IStore<T> inner, IStore<Revision<T>> revisions, IStaging<Revision<T>> staging)
        : this(
            inner,
            new Lazy<Task>(() => RevisionNoting(revisions, staging))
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

    /// <summary>The entities, streamed once the revisions are noted.</summary>
    private static async IAsyncEnumerable<T> Begun(Lazy<Task> revisionNoting, IAsyncEnumerable<T> entities)
    {
        await revisionNoting.Value;
        await foreach (var entity in entities)
            yield return entity;
    }

    /// <summary>Notes every revision as read, whether it is stored or not.</summary>
    private static async Task RevisionNoting(IStore<Revision<T>> revisions, IStaging<Revision<T>> staging)
    {
        var entities = staging.Entities(
            new RevisionStore<T>(revisions)
        );
        foreach (var id in new RevisionIds())
            await entities.Entity(id);
    }
}
