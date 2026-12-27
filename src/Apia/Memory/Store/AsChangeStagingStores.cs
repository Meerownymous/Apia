using Apia.Sources;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Change staging stores with the store of one entity.</summary>
public sealed class AsChangeStagingStores<TChangeSet, TEntity>(Func<TChangeSet, IStore<TEntity>> changeSetAsStore)
    : ChangeStagingStoresEnvelope<TChangeSet>(new EntityStagingStores(changeSetAsStore))
{
    private sealed class EntityStagingStores(Func<TChangeSet, IStore<TEntity>> changeSetAsStore)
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
                    _ => new None(typeof(T))
                );
    }
}
