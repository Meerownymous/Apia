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
        typeof(T) == typeof(TEntity)
            ? OneOf<IStore<T>, None>.FromT0(
                // The interface is open to any entity and this class is made for one, so the type alone links the two.
#pragma warning disable STRICT1021
                (IStore<T>)changeSetAsStore(changeSet)
#pragma warning restore STRICT1021
            )
            : inner.Store<T>(changeSet);
}
