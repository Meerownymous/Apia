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
    /// Every entity of type T satisfying every one of the given conditions, and every entity of type T
    /// where none is given. This is the single channel through which a backend pushes filtering into
    /// its own query language, and it takes several conditions so that everything which narrows a read
    /// goes down it together: a caller's condition and the condition a scope states alike.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
