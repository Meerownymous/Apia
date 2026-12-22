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
    // What is kept for each entity asks for its store anew, for a store belongs to one change set.
    private readonly PresetKindValues<Func<TChangeSet, OneOf<IStore<TEntity>, None>>> stores = new(changeSet =>
        OneOf<IStore<TEntity>, None>.FromT0(
            changeSetAsStore(changeSet)
        )
    );

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        stores.Value<Func<TChangeSet, OneOf<IStore<T>, None>>, IChangeStagingStores<TChangeSet>>(
            inner,
            static others => others.Store<T>
        )(changeSet);
}
