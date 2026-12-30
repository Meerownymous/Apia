using Apia.Sources;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>Stores with the features that the blueprint gives each entity.</summary>
public sealed class ImprintedStores(IBlueprint blueprint, IStores inner, ICountedReads reads, ICommitCounts counts) : IStores
{
    private readonly StickyObjectSource imprintedStores = new();

    /// <summary>Stores with the given commit counts.</summary>
    public ImprintedStores(IBlueprint blueprint, IStores inner, ICommitCounts counts)
        : this(
            blueprint,
            inner,
            new StoreCountedReads(inner, counts),
            counts
        )
    {
    }

    public IStore<T> Store<T>() =>
        imprintedStores.Object(
            (blueprint, inner, reads, counts),
            static parts =>
                parts.blueprint.Imprinted(
                    parts.inner.Store<T>(),
                    parts.reads,
                    parts.counts
                )
        );
}
