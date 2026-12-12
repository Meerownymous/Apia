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

    /// <summary>
    /// Every entity satisfying all given conditions, ascending by id as <see cref="All"/> streams them; every one when
    /// none is given. A condition is written in Apia's condition language (entity members, values with storable texts,
    /// comparisons, &amp;&amp;, || and !, string Contains/StartsWith/EndsWith with values, Contains over a collection of
    /// values, Any over a member array asking such a containment of an item's Guid or string), and any other construct
    /// throws with a message naming it. See docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md. A
    /// read of a <see cref="Blobs.AsBlob{T}"/> throws as well.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
