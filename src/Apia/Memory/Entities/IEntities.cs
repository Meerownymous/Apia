using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Entities: one by id, all, or narrowed by conditions.</summary>
public interface IEntities<T>
{
    /// <summary>The entity with the given id, or <see cref="NotFound"/> where there is none.</summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>
    /// Every entity, all of them being read, ascending by id as the 32 hexadecimal digits of the ids compare.
    /// </summary>
    IAsyncEnumerable<T> All();

    /// <summary>Every entity satisfying all given conditions, ascending by id; every one when none is given.</summary>
    /// <remarks>
    /// A construct outside Apia's condition language throws with a message naming it, as does a read of a
    /// <see cref="Blobs.IBlob{T}"/>; see docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md.
    /// </remarks>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
