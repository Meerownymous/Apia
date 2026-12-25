using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Counted reads that behave as the given ones.</summary>
public abstract class CountedReadsEnvelope(ICountedReads inner) : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities) =>
        inner.Entities<T>(entities);
}
