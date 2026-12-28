namespace Apia.Memory.Store;

/// <summary>Store whose every read and write waits for its turn at the guard.</summary>
// All and Matching read every entity before their turn ends.
public sealed class TurnTakingStore<T>(IGuard guard, IStore<T> inner)
    : StoreEnvelope<T>(
        id => guard.Run(() => inner.Entity(id)),
        ids => guard.Run(() => inner.Versions(ids)),
        () => ReadInOneTurn(guard, inner.All),
        conditions => ReadInOneTurn(guard, () => inner.Matching(conditions)),
        (saved, removed, reads) =>
            guard.Run(async () =>
            {
                await inner.Write(saved, removed, reads);
                return saved;
            })
    )
{
    private static async IAsyncEnumerable<T> ReadInOneTurn(IGuard guard, Func<IAsyncEnumerable<T>> entities)
    {
        foreach (var entity in
            await guard.Run(() =>
                BufferedEntities(entities())
            )
        )
            yield return entity;
    }

    private static async Task<IReadOnlyCollection<T>> BufferedEntities(IAsyncEnumerable<T> entities)
    {
        var settledEntities = new List<T>();
        await foreach (var entity in entities)
            settledEntities.Add(entity);
        return settledEntities;
    }
}
