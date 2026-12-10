using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stored entities of type T, each at a version.</summary>
public interface IStore<T>
{
    /// <summary>
    /// The stored entity with the given id at the version it is stored at, or <see cref="NotFound"/>.
    /// </summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>The stored version of each given id, by id; an id that holds nothing is left out.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity of type T.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every stored entity of type T satisfying all given conditions, every one when none is given; the
    /// conditions are in Apia's condition language.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Stores the given entities under fresh versions and removes the given ids, all or nothing, resting on the given
    /// reads: where one has moved, nothing is written and <see cref="System.Data.DBConcurrencyException"/> is thrown.
    /// A store that holds its writing back throws when that writing is published.
    /// </summary>
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read);
}
