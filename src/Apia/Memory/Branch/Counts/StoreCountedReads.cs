using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Counted reads of the given stores, which read the commit count first.</summary>
public sealed class StoreCountedReads(IStores stores, ICommitCounts counts) : ICountedReads
{
    public async IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities)
    {
        await foreach (var entity in
            entities(
                // The count is read before the entities, so they are never older than their count.
                await counts.Count<T>(),
                stores.Store<T>()
            )
        )
            yield return entity;
    }
}
