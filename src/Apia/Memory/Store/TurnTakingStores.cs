using System.Collections.Concurrent;

namespace Apia.Memory.Store;

/// <summary>The given stores, every read and write taking a turn of the guard.</summary>
public sealed class TurnTakingStores(IGuard guard, IStores inner) : IStores
{
    private readonly ConcurrentDictionary<Type, object> turnTakingStores = new();

    public IStore<T> Store<T>() =>
        // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
        (IStore<T>)turnTakingStores.GetOrAdd(
            typeof(T),
            static (_, stores) => stores.TurnTakingStore<T>(),
            this
        );
#pragma warning restore STRICT1021

    private IStore<T> TurnTakingStore<T>() => new TurnTakingStore<T>(guard, inner.Store<T>());
}
