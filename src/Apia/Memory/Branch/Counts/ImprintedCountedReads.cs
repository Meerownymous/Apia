using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>The given counted reads, whose stores are imprinted as the function imprints them.</summary>
public sealed class ImprintedCountedReads(ICountedReads inner, Func<IStores, IStores> storesAsImprinted) : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities) =>
        inner.Entities<T>((count, stores) =>
            entities(
                count,
                storesAsImprinted(stores)
            )
        );

    public Task Raise<T>() => inner.Raise<T>();
}
