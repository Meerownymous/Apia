using System.Collections.Concurrent;

namespace Apia.Memory.Store;

/// <summary>
/// A backend's own stores with the specialised ones in their place, each made once in the given transaction.
/// </summary>
public sealed class SpecialisedStores<TTransaction>(
    IStores own,
    IStoresIn<TTransaction> specialised,
    TTransaction transaction
)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> made = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)made.GetOrAdd(typeof(T), static (_, stores) => stores.Resolved<T>(), this);

    /// <summary>The specialised store of type T where one was composed, the backend's own otherwise.</summary>
    private IStore<T> Resolved<T>() =>
        specialised.Store<T>(transaction)
            .Match(store => store, _ => own.Store<T>());
}
