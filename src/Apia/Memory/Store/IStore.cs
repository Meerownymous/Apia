using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// The persistence of one entity type inside one backend, beneath its entities; a use case saves through a branch
/// and reads through the entities of a recall, and a backend author implements this for a medium.
/// A specialised store is a seam: a memory's composition gives it one entity type through
/// <see cref="IStoresPerCommit{TCommit}"/>, and it writes only through what the memory's commit hands it, so a commit
/// stays all or nothing.
/// </summary>
public interface IStore<T>
{
    /// <summary>
    /// The stored entity with the given id at the version it is stored at, or <see cref="NotFound"/>.
    /// </summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>
    /// The stored version of each given id, by id, leaving out ids the store holds nothing for; ask for all ids
    /// of a commit at once.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity of type T.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every stored entity of type T satisfying all given conditions, every one when none is given; the
    /// conditions are in Apia's condition language.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Stores the given entities under fresh versions and removes the given ids as one all-or-nothing writing,
    /// which stands on the given reads: a read that has moved refuses the writing with
    /// <see cref="System.Data.DBConcurrencyException"/>, thrown here or when the memory's commit publishes it,
    /// and nothing of it is written. The writing reaches the medium when the memory's commit publishes it; only
    /// a commit step calls it.
    /// </summary>
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read);
}
