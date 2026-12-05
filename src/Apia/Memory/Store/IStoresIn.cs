using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// Specialised stores of a memory, each one made in the transaction a piece of the memory's work runs in:
/// the seam where one entity type leaves its backend's own store. Every store of a memory commits in the
/// memory's one transaction, so a commit touching a specialised store and any other stays all or nothing.
/// A type that belongs in another system belongs in another bounded context with a memory of its own.
/// </summary>
/// <typeparam name="TTransaction">
/// What a backend commits in: the held-back writings on Ram, the publication on File, the session on Postgres.
/// </typeparam>
public interface IStoresIn<in TTransaction>
{
    /// <summary>
    /// The specialised store of type T, made in the given transaction and writing nowhere else, or
    /// <see cref="None"/> where T keeps its backend's own store.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TTransaction transaction);
}
