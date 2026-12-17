using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>The given counted reads, whose stores are imprinted as the function imprints them.</summary>
public sealed class ImprintedCountedReads(ICountedReads inner, Func<IStores, IStores> storesAsImprinted) : ICountedReads
{
    public Task<TAnswer> Answer<T, TAnswer>(Func<long, IStores, Task<TAnswer>> answer) =>
        inner.Answer<T, TAnswer>((count, stores) =>
            answer(
                count,
                storesAsImprinted(stores)
            )
        );

    public IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities) =>
        inner.Entities<T>((count, stores) =>
            entities(
                count,
                storesAsImprinted(stores)
            )
        );
}
