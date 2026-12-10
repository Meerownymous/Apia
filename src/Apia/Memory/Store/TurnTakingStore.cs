using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// The given store, every read and write taking a turn of the guard; All and Matching are read to their end within
/// theirs.
/// </summary>
public sealed class TurnTakingStore<T>(IGuard guard, IStore<T> inner) : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) => guard.Run(() => inner.Entity(id));

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) =>
        guard.Run(() => inner.Versions(ids));

    public async IAsyncEnumerable<T> All()
    {
        foreach (var entity in await guard.Run(() => Settled(inner.All())))
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        foreach (var entity in
            await guard.Run(() =>
                Settled(
                    inner.Matching(conditions)
                )
            )
        )
            yield return entity;
    }

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        guard.Run(async () =>
        {
            await inner.Write(saved, removed, reads);
            return saved;
        });

    private static async Task<IReadOnlyCollection<T>> Settled(IAsyncEnumerable<T> entities)
    {
        var settledEntities = new List<T>();
        await foreach (var entity in entities)
            settledEntities.Add(entity);
        return settledEntities;
    }
}
