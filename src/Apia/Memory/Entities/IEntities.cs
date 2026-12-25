using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Stored entities of one kind, read by id, by conditions or all together.</summary>
public interface IEntities<T>
{
    /// <summary>Entity with this id, or <see cref="NotFound"/>.</summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>Every entity, ascending by id.</summary>
    // Ids are compared by their 32 hexadecimal digits.
    IAsyncEnumerable<T> All();

    /// <summary>Entities that satisfy all conditions, ascending by id.</summary>
    /// <remarks>
    /// A condition outside Apia's condition language throws, unless the entity allows unwarped filtering.
    /// </remarks>
    // Without a condition it gives every entity.
    // The exception names the part at fault (docs/adr/0074). A blob cannot be read by condition.
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
