using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Counted reads that answer as the ones given.</summary>
public abstract class CountedReadsEnvelope(ICountedReads inner) : ICountedReads
{
    public Task<TAnswer> Answer<T, TAnswer>(Func<long, IStores, Task<TAnswer>> answer) =>
        inner.Answer<T, TAnswer>(answer);

    public IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities) =>
        inner.Entities<T>(entities);
}
