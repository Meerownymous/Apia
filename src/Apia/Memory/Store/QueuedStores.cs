namespace Apia.Memory.Store;

/// <summary>
/// The stores of a backend whose reads take the turn its commits take, so every read sees a commit whole.
/// </summary>
public sealed class QueuedStores(IGuard guard, IStores inner) : IStores
{
    public IStore<T> Store<T>() => new QueuedStore<T>(guard, inner.Store<T>());
}
