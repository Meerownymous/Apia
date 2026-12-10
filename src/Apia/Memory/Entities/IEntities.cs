using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The entities of type T: one by id, all, or narrowed by conditions.</summary>
public interface IEntities<T>
{
    /// <summary>The entity with the given id, or <see cref="NotFound"/> where there is none.</summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>Every entity of type T, the whole type being read.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every entity of type T satisfying all given conditions; every one when none is given. A condition is written
    /// in Apia's condition language (entity members, values, comparisons, &amp;&amp;, || and !, string
    /// Contains/StartsWith/EndsWith with values, Contains over a collection of values), and any other construct
    /// throws with a message naming it. See docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md. A
    /// read of a <see cref="Blobs.AsBlob{T}"/> type throws as well.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
