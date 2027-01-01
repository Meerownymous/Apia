using System.Linq.Expressions;
using OneOf;
using Replycate;

namespace Apia.Memory.Store;

/// <summary>Stored entities of one kind, each with its version.</summary>
public interface IStore<T>
{
    /// <summary>Stored entity with its version, or <see cref="NoSuch{T}"/>.</summary>
    Task<OneOf<Versioned<T>, NoSuch<Guid>>> Entity(Guid id);

    /// <summary>Stored version of each id, except for ids without an entity.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity, ascending by id.</summary>
    // Ids are compared by their 32 hexadecimal digits.
    IAsyncEnumerable<T> All();

    /// <summary>Stored entities that satisfy all conditions, ascending by id.</summary>
    // Without a condition, you get every entity.
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Saves and removes everything together, or throws <see cref="System.Data.DBConcurrencyException"/> if something read
    /// has changed since.
    /// </summary>
    // Each saved entity gets a new version.
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads);
}
