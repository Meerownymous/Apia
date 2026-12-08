using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// Stores made anew for each commit, one for each entity type this holds one for. A memory composed with them keeps
/// those types in them and every other type in its backend's own stores; each store writes through what its commit
/// writes through, so a commit across them stays all or nothing. A type that belongs in another system belongs in
/// another bounded context with a memory of its own.
/// </summary>
/// <typeparam name="TCommit">
/// What a backend's commit writes through: the held-back writings on Ram, the staged files on File, the session on
/// Postgres.
/// </typeparam>
public interface IStoresPerCommit<in TCommit>
{
    /// <summary>
    /// The store of type T, made for the given commit and writing nowhere else, or <see cref="None"/> where
    /// this holds no store for T.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TCommit commit);
}
