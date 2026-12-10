using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores that hold nothing.</summary>
public sealed class EmptyChangeSetStores<TChangeSet> : IChangeSetStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) => new None(typeof(T));
}
