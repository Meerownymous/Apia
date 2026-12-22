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
    private readonly PresetKindValues<Func<TChangeSet, IStore<TEntity>>> stores = new(changeSetAsStore);

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        stores.KeptValue<Func<TChangeSet, IStore<T>>>()
            .Match(
                setAsOwnStore =>
                    OneOf<IStore<T>, None>.FromT0(
                        setAsOwnStore(changeSet)
                    ),
                _ => inner.Store<T>(changeSet)
            );
}
