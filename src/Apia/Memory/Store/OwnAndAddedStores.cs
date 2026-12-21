using Apia.Kinds;

namespace Apia.Memory.Store;

/// <summary>
/// The added store of each entity that has one, made for the given change set, and the own store of every other.
/// </summary>
public sealed class OwnAndAddedStores<TChangeSet>(
    IStores ownStores,
    IChangeStagingStores<TChangeSet> addedStores,
    TChangeSet changeSet
)
    : IStores
{
    private readonly KeptKindValues madeStores = new();

    public IStore<T> Store<T>() =>
        madeStores.Value(this, static stores => stores.Resolved<T>());

    /// <summary>The added store of an entity where there is one, its own otherwise.</summary>
    private IStore<T> Resolved<T>() =>
        addedStores.Store<T>(changeSet)
            .Match(store => store, _ => ownStores.Store<T>());
}
