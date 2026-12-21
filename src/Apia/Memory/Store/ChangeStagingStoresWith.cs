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
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        StoreKind.IsOwn<IStore<T>>()
            ? OneOf<IStore<T>, None>.FromT0(
                StoreKind.Own<IStore<T>>(
                    changeSetAsStore(changeSet)
                )
            )
            : inner.Store<T>(changeSet);

    /// <summary>The kind of the store of the one more entity, made where it is asked, for it holds nothing.</summary>
    private static ComparedOwnKind<IStore<TEntity>> StoreKind => new();
}
