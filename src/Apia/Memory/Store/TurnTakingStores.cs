namespace Apia.Memory.Store;

/// <summary>The given stores, every read and write taking a turn of the guard.</summary>
public sealed class TurnTakingStores(IGuard guard, IStores inner) : IStores
{
    public IStore<T> Store<T>() => new TurnTakingStore<T>(guard, inner.Store<T>());
}
