using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>The stored entities of one kind, each with its version.</summary>
public interface IStore<T>
{
    /// <summary>The stored entity with the given id and its version, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>The stored version of each given id, without the ids that hold nothing.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity, in ascending order of the ids.</summary>
    // Ids are compared by their 32 hexadecimal digits.
    IAsyncEnumerable<T> All();

    /// <summary>Every stored entity that satisfies all given conditions, in ascending order of the ids.</summary>
    // Without a condition it gives every entity.
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Saves and removes the given entities together, or throws <see cref="System.Data.DBConcurrencyException"/> if
    /// something read has changed since.
    /// </summary>
    // Each saved entity gets a new version.
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads);
}
