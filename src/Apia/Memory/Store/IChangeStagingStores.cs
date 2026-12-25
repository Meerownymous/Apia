using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores that stage their changes in a change set, which is written as one.</summary>
/// <typeparam name="TChangeSet">The change set: changes that are written together.</typeparam>
public interface IChangeStagingStores<in TChangeSet>
{
    /// <summary>
    /// The store of one entity, which stages its changes in the given change set only, or <see cref="None"/> if there
    /// is none.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet);
}
