using Apia.Sources;

namespace Apia.Memory.Store;

/// <summary>Stores that prefer the added store of an entity and otherwise use their own.</summary>
public sealed class OwnAndAddedStores<TChangeSet>(
    IStores ownStores,
    IChangeStagingStores<TChangeSet> addedStores,
    TChangeSet changeSet
)
    : IStores
{
    private readonly StickyObjectSource madeStores = new();

    public IStore<T> Store<T>() =>
        madeStores.Object(
            (ownStores, addedStores, changeSet),
            static parts =>
                parts.addedStores.Store<T>(parts.changeSet)
                    .Match(store => store, _ => parts.ownStores.Store<T>())
        );
}
