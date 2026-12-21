using Apia.Kinds;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The given stores, whose store of the entity remembers all entities while their commit count stands.</summary>
public sealed class RememberingStores<TEntity>(IStores inner, ICountedReads reads, ICommitCounts counts) : IStores
{
    private readonly ComparedOwnKind<IStore<TEntity>> storeKind = new();
    private readonly Lazy<IStore<TEntity>> rememberingStore = new(() =>
        new RememberingStore<TEntity>(
            inner.Store<TEntity>(),
            reads,
            counts
        )
    );

    public IStore<T> Store<T>() =>
        storeKind.Value(
            this,
            static stores => stores.rememberingStore.Value,
            static stores => stores.Inner<T>()
        );

    /// <summary>The inner store of another entity.</summary>
    private IStore<T> Inner<T>() => inner.Store<T>();
}
