using System.Collections.Concurrent;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// A backend's own stores with the specialised ones in their place, each made once in the given transaction.
/// </summary>
public sealed class SpecialisedStores<TTransaction>(
    IStores own,
    IStoresIn<TTransaction> specialised,
    TTransaction transaction)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> made = new();

    public IStore<T> Store<T>()
        => ((OneOf<IStore<T>, None>)made.GetOrAdd(typeof(T), _ => specialised.Store<T>(transaction)))
            .Match(store => store, _ => own.Store<T>());
}
