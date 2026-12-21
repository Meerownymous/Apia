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
    private readonly ComparedOwnKind<IStore<TEntity>> storeKind = new();

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        storeKind.Answer(
            (Stores: this, ChangeSet: changeSet),
            static asked => asked.Stores.Own(asked.ChangeSet),
            static asked => asked.Stores.Inner<T>(asked.ChangeSet)
        );

    /// <summary>The store of the one more entity, made for the change set.</summary>
    private IStore<TEntity> Own(TChangeSet changeSet) => changeSetAsStore(changeSet);

    /// <summary>The inner store of another entity, where there is one.</summary>
    private OneOf<IStore<T>, None> Inner<T>(TChangeSet changeSet) => inner.Store<T>(changeSet);
}
