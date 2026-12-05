using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// The persistence of one entity type inside one backend, beneath the vault. A specialised store is a seam: a
/// memory's composition gives it one entity type through <see cref="IStoresIn{TTransaction}"/>, and it writes
/// through the memory's one transaction only, so a commit stays all or nothing.
/// </summary>
public interface IStore<T>
{
    /// <summary>The stored entity with the given id at the version it is stored at, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>The stored version of each given id, by id, leaving out ids the store holds nothing for; asked as one question.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity of type T.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>Every stored entity of type T satisfying all given conditions; every one when none is given.</summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Stores the given entities under fresh versions and removes the given ids as one all-or-nothing writing.
    /// The writing reaches the medium when the memory's commit publishes it.
    /// </summary>
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed);
}
