using Apia.Kinds;

namespace Apia.Memory.Store;

/// <summary>The added store of each entity that has one, and the memory's own store for every other entity.</summary>
public sealed class OwnAndAddedStores<TChangeSet>(
    IStores ownStores,
    IChangeStagingStores<TChangeSet> addedStores,
    TChangeSet changeSet
)
    : IStores
{
    private readonly KeptKindValues madeStores = new();

    public IStore<T> Store<T>() =>
        madeStores.Value(
            (ownStores, addedStores, changeSet),
            // The added store of an entity where there is one, its own otherwise.
            static parts =>
                parts.addedStores.Store<T>(parts.changeSet)
                    .Match(store => store, _ => parts.ownStores.Store<T>())
        );
}
