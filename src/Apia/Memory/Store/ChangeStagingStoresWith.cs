using Apia.Kinds;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given change staging stores with the store of one more entity, made for each change set.</summary>
public sealed class ChangeStagingStoresWith<TChangeSet, TEntity>(
    IChangeStagingStores<TChangeSet> inner,
    Func<TChangeSet, IStore<TEntity>> changeSetAsStore
)
    : IChangeStagingStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet)
    {
        var storeKind = new ComparedOwnKind<IStore<TEntity>>();
        return storeKind.IsOwn<IStore<T>>()
            ? OneOf<IStore<T>, None>.FromT0(
                storeKind.Own<IStore<T>>(
                    changeSetAsStore(changeSet)
                )
            )
            : inner.Store<T>(changeSet);
    }
}
