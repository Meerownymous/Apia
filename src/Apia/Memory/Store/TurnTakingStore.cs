namespace Apia.Memory.Store;

/// <summary>The given store, where every read and write waits for its turn at the guard.</summary>
// All and Matching read every entity before their turn ends.
public sealed class TurnTakingStore<T>(IGuard guard, IStore<T> inner)
    : StoreEnvelope<T>(
        id => guard.Run(() => inner.Entity(id)),
        ids => guard.Run(() => inner.Versions(ids)),
        () => Settled(guard, inner.All),
        conditions => Settled(guard, () => inner.Matching(conditions)),
        (saved, removed, reads) =>
            guard.Run(async () =>
            {
                await inner.Write(saved, removed, reads);
                return saved;
            })
    )
{
    /// <summary>The entities, all read within one turn.</summary>
    private static async IAsyncEnumerable<T> Settled(IGuard guard, Func<IAsyncEnumerable<T>> entities)
    {
        foreach (var entity in
            await guard.Run(() =>
                Settled(
                    entities()
                )
            )
        )
            yield return entity;
    }

    private static async Task<IReadOnlyCollection<T>> Settled(IAsyncEnumerable<T> entities)
    {
        var settledEntities = new List<T>();
        await foreach (var entity in entities)
            settledEntities.Add(entity);
        return settledEntities;
    }
}
