using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>A blueprint that answers as the given functions do.</summary>
public abstract class BlueprintEnvelope(
    Func<IIdentities> identities,
    Func<IIndexes> indexes,
    Func<IMemory, IMemory> memoryAsImprinted,
    Func<IStores, ICommitCounts, IStores> decoratedStores
)
    : IBlueprint
{
    /// <summary>The blueprint that answers as the one given.</summary>
    public BlueprintEnvelope(IBlueprint inner) : this(inner.Identities, inner.Indexes, inner.Imprinted, inner.Decorated) { }

    /// <summary>The given blueprints as one.</summary>
    public BlueprintEnvelope(params IBlueprint[] inner)
        : this(
            new JoinedBlueprint(inner)
        )
    {
    }

    public IIdentities Identities() => identities();

    public IIndexes Indexes() => indexes();

    public IMemory Imprinted(IMemory memory) => memoryAsImprinted(memory);

    public IStores Decorated(IStores stores, ICommitCounts counts) => decoratedStores(stores, counts);
}
