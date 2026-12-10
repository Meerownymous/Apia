using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given stores, extended by the store of one more entity, made for each change set.</summary>
public sealed class ChangeSetStoresWith<TChangeSet, TEntity>(
    IChangeSetStores<TChangeSet> inner,
    Func<TChangeSet, IStore<TEntity>> changeSetAsStore
)
    : IChangeSetStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        typeof(T) == typeof(TEntity)
            ? OneOf<IStore<T>, None>.FromT0(
                (IStore<T>)changeSetAsStore(changeSet)
            )
            : inner.Store<T>(changeSet);
}
