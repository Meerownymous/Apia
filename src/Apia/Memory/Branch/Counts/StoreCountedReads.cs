using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads of the given stores, each behind the commit count of its entity.</summary>
public sealed class StoreCountedReads(IStores stores, ICommitCounts counts) : ICountedReads
{
    public async Task<TAnswer> Answer<T, TAnswer>(Func<long, IStores, Task<TAnswer>> answer) => await
        answer(
            // Read ahead of the stores, so an answer is never older than its count.
            await counts.Count<T>(),
            stores
        );

    public async IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities)
    {
        await foreach (var entity in
            entities(
                // Read ahead of the stores, so the entities are never older than their count.
                await counts.Count<T>(),
                stores
            )
        )
            yield return entity;
    }
}
