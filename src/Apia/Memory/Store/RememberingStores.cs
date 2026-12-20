using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The given stores, whose store of the entity remembers all entities while their commit count stands.</summary>
public sealed class RememberingStores<TEntity>(IStores inner, ICountedReads reads, ICommitCounts counts) : IStores
{
    private readonly Lazy<IStore<TEntity>> rememberingStore = new(() =>
        new RememberingStore<TEntity>(
            inner.Store<TEntity>(),
            reads,
            counts
        )
    );

    public IStore<T> Store<T>() =>
        // The interface is open to any entity and this class is made for one, so the type alone links the two.
#pragma warning disable STRICT1021
        typeof(T) == typeof(TEntity)
            ? (IStore<T>)rememberingStore.Value
            : inner.Store<T>();
#pragma warning restore STRICT1021
}
