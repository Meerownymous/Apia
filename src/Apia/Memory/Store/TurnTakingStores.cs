using System.Collections.Concurrent;

namespace Apia.Memory.Store;

/// <summary>The given stores, every read and write taking a turn of the guard.</summary>
public sealed class TurnTakingStores(IGuard guard, IStores inner) : IStores
{
    private readonly ConcurrentDictionary<Type, object> turnTakingStores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)turnTakingStores.GetOrAdd(
            typeof(T),
            static (_, stores) => stores.TurnTakingStore<T>(),
            this
        );

    private IStore<T> TurnTakingStore<T>() => new TurnTakingStore<T>(guard, inner.Store<T>());
}
