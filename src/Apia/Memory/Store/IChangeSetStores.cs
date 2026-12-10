using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores, each putting its changes into a change set.</summary>
/// <typeparam name="TChangeSet">Changes that are written together.</typeparam>
public interface IChangeSetStores<in TChangeSet>
{
    /// <summary>
    /// The store of one entity, putting its changes into the given change set and nowhere else, or
    /// <see cref="None"/> where there is none for it.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet);
}
