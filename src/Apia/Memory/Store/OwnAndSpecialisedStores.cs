using System.Collections.Concurrent;

namespace Apia.Memory.Store;

/// <summary>
/// The specialised store of each entity that has one, made for the given target, and the own store of every other.
/// </summary>
public sealed class OwnAndSpecialisedStores<TTarget>(
    IStores ownStores,
    ITargetedStores<TTarget> specialisedStores,
    TTarget target
)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> madeStores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)madeStores.GetOrAdd(typeof(T), static (_, stores) => stores.Resolved<T>(), this);

    /// <summary>The specialised store of an entity where there is one, its own otherwise.</summary>
    private IStore<T> Resolved<T>() =>
        specialisedStores.Store<T>(target)
            .Match(store => store, _ => ownStores.Store<T>());
}
