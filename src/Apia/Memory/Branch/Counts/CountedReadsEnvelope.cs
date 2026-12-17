using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Counted reads that answer as the ones given.</summary>
public abstract class CountedReadsEnvelope(ICountedReads inner) : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities) =>
        inner.Entities<T>(entities);

    public Task Raise<T>() => inner.Raise<T>();
}
