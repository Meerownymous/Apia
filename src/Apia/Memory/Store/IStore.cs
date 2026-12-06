using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// The persistence of one entity type inside one backend, beneath the vault; a use case saves through a branch
/// and reads through a vault, and a backend author implements this for a medium.
/// A specialised store is a seam: a memory's composition gives it one entity type through
/// <see cref="IStoresIn{TTransaction}"/>, and it writes through the memory's one transaction only, so a commit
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
    /// The stored version of each given id, as the one-argument form answers it, asked in one step with staging
    /// the given entities under fresh versions and the removal of the given ids as one all-or-nothing writing;
    /// the writing reaches the medium when the memory's commit publishes it, and only a commit step stages one.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed);
}
