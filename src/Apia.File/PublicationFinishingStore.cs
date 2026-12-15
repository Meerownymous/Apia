using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given store, which finishes an interrupted publication of its change set and then reads under the guard.
/// </summary>
public sealed class PublicationFinishingStore<T>(IFileChangeSet changeSet, IGuard guard, IStore<T> inner) : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await changeSet.Resume();
        return await guard.Run(() => inner.Entity(id));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await changeSet.Resume();
        return await guard.Run(() => inner.Versions(ids));
    }

    public IAsyncEnumerable<T> All() => Begun(inner.All());

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Begun(
            inner.Matching(conditions)
        );

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        await changeSet.Resume();
        await inner.Write(saved, removed, reads);
    }

    /// <summary>
    /// The stream, begun under the guard once the publication is whole and read on after the guard is let go.
    /// </summary>
    private async IAsyncEnumerable<T> Begun(IAsyncEnumerable<T> entities)
    {
        await changeSet.Resume();
        await using var enumerator = entities.GetAsyncEnumerator();
        var more = await guard.Run(async () => await enumerator.MoveNextAsync());
        while (more)
        {
            yield return enumerator.Current;
            more = await enumerator.MoveNextAsync();
        }
    }
}
