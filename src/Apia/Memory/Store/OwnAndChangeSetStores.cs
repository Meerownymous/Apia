using System.Collections.Concurrent;

namespace Apia.Memory.Store;

/// <summary>
/// The specialised store of each entity that has one, made for the given change set, and the own store of every other.
/// </summary>
public sealed class OwnAndChangeSetStores<TChangeSet>(
    IStores ownStores,
    IChangeSetStores<TChangeSet> changeSetStores,
    TChangeSet changeSet
)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> madeStores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)madeStores.GetOrAdd(typeof(T), static (_, stores) => stores.Resolved<T>(), this);

    /// <summary>The specialised store of an entity where there is one, its own otherwise.</summary>
    private IStore<T> Resolved<T>() =>
        changeSetStores.Store<T>(changeSet)
            .Match(store => store, _ => ownStores.Store<T>());
}
