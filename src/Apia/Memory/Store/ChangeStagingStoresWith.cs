using Apia.Sources;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Change staging stores with a store for one more entity.</summary>
public sealed class ChangeStagingStoresWith<TChangeSet, TEntity>(
    IChangeStagingStores<TChangeSet> inner,
    Func<TChangeSet, IStore<TEntity>> changeSetAsStore
)
    : IChangeStagingStores<TChangeSet>
{
    private readonly PresetObjectSource<Func<TChangeSet, IStore<TEntity>>> stores = new(changeSetAsStore);

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        stores.Object<Func<TChangeSet, IStore<T>>>()
            .Match(
                setAsOwnStore =>
                    OneOf<IStore<T>, None>.FromT0(
                        setAsOwnStore(changeSet)
                    ),
                _ => inner.Store<T>(changeSet)
            );
}
