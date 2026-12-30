using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores that stage their changes in a change set, which is written as one.</summary>
/// <typeparam name="TChangeSet">The change set: changes that are written together.</typeparam>
public interface IChangeStagingStores<in TChangeSet>
{
    /// <summary>Store of one entity that stages only in the given change set, or <see cref="None"/>.</summary>
    OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet);
}
