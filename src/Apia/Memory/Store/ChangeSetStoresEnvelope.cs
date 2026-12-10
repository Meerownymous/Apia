using OneOf;

namespace Apia.Memory.Store;

/// <summary>Change set stores that answer as the ones given.</summary>
public abstract class ChangeSetStoresEnvelope<TChangeSet>(IChangeSetStores<TChangeSet> inner) : IChangeSetStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) => inner.Store<T>(changeSet);
}
