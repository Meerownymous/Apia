using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>
/// Read access to the entities of a single type within a memory: one by id, all, or narrowed by conditions.
/// </summary>
/// <remarks>
/// Read by id through a branch, an entity is remembered at its version and the commit protects the decision
/// made on it. Reads outside a branch note nothing.
/// </remarks>
public interface IVault<T>
{
    /// <summary>
    /// The entity with the given id, or <see cref="NotFound"/> when the memory holds none; the cheapest read,
    /// and the one a commit protects when it runs through a branch.
    /// </summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>
    /// Every entity of type T the memory holds; for small types, since it reads the whole type. Ask a query for
    /// anything larger.
    /// </summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every entity of type T satisfying all given conditions; every one when none is given. A condition is
    /// written in Apia's condition language (entity members, values, comparisons, &amp;&amp;, || and !, string
    /// Contains/StartsWith/EndsWith with values, Contains over a collection of values), and any other construct
    /// stops the read on every backend with a message naming it; compute the rest before the read or give the
    /// query a warp. See docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md. A read of a
    /// <see cref="Blobs.AsBlob{T}"/> type stops as well: a blob is read by id or as a whole. Read through a
    /// branch, the stream is a question its commit asks again, with the values the conditions held.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
