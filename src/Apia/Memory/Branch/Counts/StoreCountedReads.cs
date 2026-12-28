using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Counted reads from stores.</summary>
public sealed class StoreCountedReads(IStores stores, ICommitCounts counts) : ICountedReads
{
    public async IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities)
    {
        await foreach (var entity in
            entities(
                await CountBeforeEntities<T>(),
                stores.Store<T>()
            )
        )
            yield return entity;
    }

    private Task<long> CountBeforeEntities<T>() => counts.Count<T>();
}
