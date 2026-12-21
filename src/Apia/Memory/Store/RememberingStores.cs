using Apia.Kinds;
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
        StoreKind.IsOwn<IStore<T>>()
            ? StoreKind.Own<IStore<T>>(rememberingStore.Value)
            : inner.Store<T>();

    /// <summary>The kind of the store of the entity, made where it is asked, for it holds nothing.</summary>
    private static ComparedOwnKind<IStore<TEntity>> StoreKind => new();
}
