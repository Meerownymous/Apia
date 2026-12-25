using OneOf;

namespace Apia.Memory.Store;

/// <summary>Change staging stores that have no store for any entity.</summary>
public sealed class EmptyChangeStagingStores<TChangeSet> : IChangeStagingStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) => new None(typeof(T));
}
