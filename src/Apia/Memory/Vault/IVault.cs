using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>Read access to the entities of a single type within a memory.</summary>
public interface IVault<T>
{
    /// <summary>The entity with the given id, or <see cref="NotFound"/> when the memory holds none.</summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>Every entity of type T the memory holds.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every entity of type T satisfying all given conditions; every one when none is given.
    /// A condition is written in Apia's condition language (entity members, values, comparisons, &amp;&amp;, || and !,
    /// string Contains/StartsWith/EndsWith with values, Contains over a collection of values), and any other construct
    /// stops the read on every backend — see docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
