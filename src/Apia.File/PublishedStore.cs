using System.Linq.Expressions;
using Apia;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// A store whose reads see the memory's publication whole: an interrupted one is finished first, and a read
/// runs beside other readers while no publication goes out. The given store resumes nothing itself, since a
/// resume inside the readers' turn would wait on that turn.
/// </summary>
public sealed class PublishedStore<T>(IPublication publication, IGuard guard, IStore<T> inner) : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await publication.Resume();
        return await guard.Outcome(() => inner.Entity(id));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await publication.Resume();
        return await guard.Outcome(() => inner.Versions(ids));
    }

    public async IAsyncEnumerable<T> All()
    {
        foreach (var entity in await Settled(inner.All()))
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        foreach (var entity in await Settled(inner.Matching(conditions)))
            yield return entity;
    }

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        await publication.Resume();
        await inner.Write(saved, removed, read);
    }

    /// <summary>Every entity the stream yields, read in one go once the publication stands whole.</summary>
    private async Task<IReadOnlyCollection<T>> Settled(IAsyncEnumerable<T> streamed)
    {
        await publication.Resume();
        return await guard.Outcome(async () => (IReadOnlyCollection<T>)await streamed.ToListAsync());
    }
}
