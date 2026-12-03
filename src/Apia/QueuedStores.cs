namespace Apia;

/// <summary>
/// The stores of a backend whose reads take the turn its commits take, so that no read falls between
/// the writes of one commit and sees one entity type already changed and another not yet.
/// </summary>
public sealed class QueuedStores(IExclusiveUse use, IStores inner) : IStores
{
    public IEntityStore<T> Store<T>() => new QueuedEntityStore<T>(use, inner.Store<T>());
}
