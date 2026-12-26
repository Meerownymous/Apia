using Apia.Sources;

namespace Apia.Memory.Store;

/// <summary>Added store of each entity that has one, own store for every other.</summary>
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
            // The added store of an entity where there is one, its own otherwise.
            static parts =>
                parts.addedStores.Store<T>(parts.changeSet)
                    .Match(store => store, _ => parts.ownStores.Store<T>())
        );
}
