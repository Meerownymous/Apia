using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The given store, whose first read notes every revision of its entity as read in the given staging.</summary>
public sealed class RevisionNotingStore<T>(
    IStore<T> inner,
    IStore<Revision<T>> revisions,
    IStaging<Revision<T>> noted
)
    : IStore<T>
{
    // A revision noted ahead of the read is older than whatever a commit writes meanwhile.
    private readonly Lazy<Task> noting = new(() => Noting(revisions, noted));

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await noting.Value;
        return await inner.Entity(id);
    }

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public IAsyncEnumerable<T> All() => Begun(inner.All());

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Begun(
            inner.Matching(conditions)
        );

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read) =>
        inner.Write(saved, removed, read);

    /// <summary>The entities, begun once the revisions are noted.</summary>
    private async IAsyncEnumerable<T> Begun(IAsyncEnumerable<T> entities)
    {
        await noting.Value;
        await foreach (var entity in entities)
            yield return entity;
    }

    /// <summary>The noting of every revision the store holds or lacks.</summary>
    private static async Task Noting(IStore<Revision<T>> revisions, IStaging<Revision<T>> noted)
    {
        var read = noted.Entities(
            new RevisionStore<T>(revisions)
        );
        foreach (var id in new RevisionIds())
            await read.Entity(id);
    }
}
