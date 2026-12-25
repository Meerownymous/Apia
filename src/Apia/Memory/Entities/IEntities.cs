using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The stored entities of one kind, read by id, by conditions or all together.</summary>
public interface IEntities<T>
{
    /// <summary>The entity with the given id, or <see cref="NotFound"/> if there is none.</summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>Every entity, in ascending order of the ids.</summary>
    // Ids are compared by their 32 hexadecimal digits.
    IAsyncEnumerable<T> All();

    /// <summary>Every entity that satisfies all given conditions, in ascending order of the ids.</summary>
    /// <remarks>
    /// A condition outside Apia's condition language throws, unless the entity allows unwarped filtering.
    /// </remarks>
    // Without a condition it gives every entity.
    // The exception names the part at fault, and docs/adr/0074 gives the reasons. A blob cannot be read by condition.
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
