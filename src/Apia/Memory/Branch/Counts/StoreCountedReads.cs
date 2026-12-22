using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads of the given stores, each behind the commit count of its entity.</summary>
public sealed class StoreCountedReads(IStores stores, ICommitCounts counts) : ICountedReads
{
    public async IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities)
    {
        await foreach (var entity in
            entities(
                // Read ahead of the store, so the entities are never older than their count.
                await counts.Count<T>(),
                stores.Store<T>()
            )
        )
            yield return entity;
    }
}
