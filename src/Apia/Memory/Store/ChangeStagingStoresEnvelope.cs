using OneOf;

namespace Apia.Memory.Store;

/// <summary>Change staging stores that answer as the ones given.</summary>
public abstract class ChangeStagingStoresEnvelope<TChangeSet>(IChangeStagingStores<TChangeSet> inner) : IChangeStagingStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) => inner.Store<T>(changeSet);
}
