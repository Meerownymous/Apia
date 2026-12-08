using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// What a memory gives back. Ask a query for what a use case computes over many entities and ask its entities for
/// one entity or a narrowed read.
/// </summary>
public interface IRecall
{
    /// <summary>
    /// The results of the given aggregate query, from its registered warp or from the query itself through this
    /// recall; the same results on every backend.
    /// </summary>
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);

    /// <summary>
    /// The result of the given projection query, from its registered warp or from the query itself through this
    /// recall; the same result on every backend.
    /// </summary>
    Task<T> Projection<T>(IProjectionQuery<T> query);

    /// <summary>Read access to the entities of type T: one by id, all, or narrowed by conditions.</summary>
    IEntities<T> Entities<T>();
}
