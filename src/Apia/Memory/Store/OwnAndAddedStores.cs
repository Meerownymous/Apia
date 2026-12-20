using System.Collections.Concurrent;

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
    private readonly ConcurrentDictionary<Type, object> madeStores = new();

    public IStore<T> Store<T>() =>
        // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
        (IStore<T>)madeStores.GetOrAdd(typeof(T), static (_, stores) => stores.Resolved<T>(), this);
#pragma warning restore STRICT1021

    /// <summary>The added store of an entity where there is one, its own otherwise.</summary>
    private IStore<T> Resolved<T>() =>
        addedStores.Store<T>(changeSet)
            .Match(store => store, _ => ownStores.Store<T>());
}
