namespace Apia;

/// <summary>
/// The stores of a backend whose reads take the turn its commits take, so that no read falls between
/// the writes of one commit and sees one entity type already changed and another not yet.
/// </summary>
public sealed class QueuedStores(ITurn turn, IStores inner) : IStores
{
    public IEntityStore<T> Store<T>() where T : notnull => new QueuedEntityStore<T>(turn, inner.Store<T>());
}
