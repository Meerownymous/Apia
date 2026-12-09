namespace Apia.Memory.Store;

/// <summary>
/// The stores of a backend whose reads take the turn its commits take, so every read sees a commit whole.
/// </summary>
public sealed class TurnTakingStores(IGuard guard, IStores inner) : IStores
{
    public IStore<T> Store<T>() => new TurnTakingStore<T>(guard, inner.Store<T>());
}
