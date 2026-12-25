using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores that stage their changes in a change set, written as one.</summary>
/// <typeparam name="TChangeSet">The change set: changes that are written together.</typeparam>
public interface IChangeStagingStores<in TChangeSet>
{
    /// <summary>Store of one entity that stages in the given change set only, or <see cref="None"/>.</summary>
    OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet);
}
