using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stored entities, each at a version.</summary>
public interface IStore<T>
{
    /// <summary>
    /// The stored entity with the given id at the version it is stored at, or <see cref="NotFound"/>.
    /// </summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>The stored version of each given id, by id; an id that holds nothing is left out.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity, ascending by id as the 32 hexadecimal digits of the ids compare.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every stored entity satisfying all given conditions, ascending by id as <see cref="All"/> streams them, every
    /// one when none is given; the conditions are in Apia's condition language.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Stores the given entities under fresh versions and removes the given ids, all or nothing; where one of the given
    /// reads has moved, nothing is written and <see cref="System.Data.DBConcurrencyException"/> is thrown, once the
    /// store writes.
    /// </summary>
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads);
}
