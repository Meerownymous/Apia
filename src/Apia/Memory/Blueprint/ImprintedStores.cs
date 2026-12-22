using Apia.Kinds;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>The given stores, the store of each entity imprinted once by the blueprint.</summary>
public sealed class ImprintedStores(IBlueprint blueprint, IStores inner, ICountedReads reads, ICommitCounts counts) : IStores
{
    private readonly KeptKindValues imprintedStores = new();

    /// <summary>The given stores, imprinted by the blueprint, whose entities are read behind their commit counts.</summary>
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
        imprintedStores.Value(
            (blueprint, inner, reads, counts),
            static parts =>
                parts.blueprint.Imprinted(
                    parts.inner.Store<T>(),
                    parts.reads,
                    parts.counts
                )
        );
}
