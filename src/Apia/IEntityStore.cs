using System.Linq.Expressions;
using OneOf;

namespace Apia;

/// <summary>The persistence of a single entity type inside one backend. Below the vault, never seen by a use case.</summary>
public interface IEntityStore<T> where T : notnull
{
    /// <summary>The stored entity with the given id at the version it is stored at, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>
    /// The version each of the given ids is stored at, by id, an id the store holds no entity for left
    /// out. Asked for the whole set at once rather than one id after another, so that a store pays what
    /// its medium charges for one question: one parse of a file, a fixed number of round trips to a
    /// database. This is what a commit compares what its branch read against, and it needs the versions
    /// alone — never the entities, which a comparison by version never looks at.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every stored entity of type T.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every stored entity of type T satisfying every one of the given conditions, and every stored
    /// entity of type T where none is given.
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);

    /// <summary>
    /// Stores the given entities and removes the given ids in a single write, giving every stored
    /// entity a fresh version. A write that fails leaves every already stored entity as it was.
    /// <para>
    /// The write reaches the medium when the memory's commit publishes it, not necessarily when this
    /// returns: a store holds it wherever its backend keeps a commit's work until the commit is one
    /// step — a Marten session, a file written beside the one it replaces. That is what lets a commit
    /// over several entity types be all or nothing.
    /// </para>
    /// </summary>
    Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed);
}
