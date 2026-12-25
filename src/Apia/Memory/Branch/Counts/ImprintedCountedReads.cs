using Apia.Memory.Blueprint;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>The given counted reads, from stores that have the feature added.</summary>
public sealed class ImprintedCountedReads(ICountedReads inner, IFeature feature, ICommitCounts counts) : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities) =>
        inner.Entities<T>((count, store) =>
            entities(
                count,
                feature.Imprinted(store, inner, counts)
            )
        );
}
