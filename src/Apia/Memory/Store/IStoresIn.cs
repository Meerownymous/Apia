using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// Stores made in a transaction, one for each entity type this holds one for. A memory composed with them keeps
/// those types in them and every other type in its backend's own stores; each store writes through the
/// transaction it is made in, so a commit across them stays all or nothing. A type that belongs in another
/// system belongs in another bounded context with a memory of its own.
/// </summary>
/// <typeparam name="TTransaction">
/// What a backend commits in: the held-back writings on Ram, the publication on File, the session on Postgres.
/// </typeparam>
public interface IStoresIn<in TTransaction>
{
    /// <summary>
    /// The store of type T, made in the given transaction and writing nowhere else, or <see cref="None"/> where
    /// this holds no store for T.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TTransaction transaction);

    /// <summary>Whether this holds a store for T, answered without a transaction.</summary>
    bool Includes<T>();
}
