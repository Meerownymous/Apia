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
    /// Every stored entity satisfying all given conditions in Apia's condition language, ascending by id; every one
    /// when none is given.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Stores the given entities under fresh versions and removes the ids, all or nothing; a moved read throws
    /// <see cref="System.Data.DBConcurrencyException"/>, nothing written.
    /// </summary>
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads);
}
