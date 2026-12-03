namespace Apia.Memory.Store;

/// <summary>
/// The stores of a backend whose reads take the turn its commits take, so that no read falls between
/// the writes of one commit and sees one entity type already changed and another not yet.
/// </summary>
public sealed class QueuedStores(IGuard guard, IStores inner) : IStores
{
    public IStore<T> Store<T>() => new QueuedStore<T>(guard, inner.Store<T>());
}
