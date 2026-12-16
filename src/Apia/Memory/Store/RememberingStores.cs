using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The given stores, whose store of the entity remembers its answers while its commit count stands.</summary>
public sealed class RememberingStores<TEntity>(IStores inner, ICommitCounts counts) : IStores
{
    private readonly Lazy<IStore<TEntity>> rememberingStore = new(() =>
        new RememberingStore<TEntity>(
            inner.Store<TEntity>(),
            counts
        )
    );

    public IStore<T> Store<T>() =>
        typeof(T) == typeof(TEntity)
            ? (IStore<T>)rememberingStore.Value
            : inner.Store<T>();
}
