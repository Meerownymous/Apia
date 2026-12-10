using System.Collections.Concurrent;

namespace Apia.Memory.Store;

/// <summary>The stores of its own, with the specialised ones in their place, each made once and for the given target.</summary>
public sealed class OwnAndSpecialisedStores<TTarget>(
    IStores own,
    ITargetedStores<TTarget> specialised,
    TTarget target
)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> made = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)made.GetOrAdd(typeof(T), static (_, stores) => stores.Resolved<T>(), this);

    /// <summary>The specialised store of type T where there is one, its own otherwise.</summary>
    private IStore<T> Resolved<T>() =>
        specialised.Store<T>(target)
            .Match(store => store, _ => own.Store<T>());
}
