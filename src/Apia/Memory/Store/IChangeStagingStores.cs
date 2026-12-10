using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores that stage their changes in a change set.</summary>
/// <typeparam name="TChangeSet">The change set: changes that are written together.</typeparam>
public interface IChangeStagingStores<in TChangeSet>
{
    /// <summary>
    /// The store of one entity, staging its changes in the given change set and nowhere else, or
    /// <see cref="None"/> where there is none for it.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet);
}
