using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A question with many answers, carrying its own implementation so that it runs unchanged on every backend.
/// </summary>
/// <remarks>
/// Write it as a record whose values are public, since a warp reads them, and read only through the recall it
/// is given. Feeds and listings are aggregates. Ask it through <c>recall.Aggregate(query)</c>. A slow backend
/// gets its own answer through an <see cref="IAggregateWarp{TQuery,T}"/>. A query is deterministic: asked of
/// the same entities it answers the same, reading neither clock nor randomness. Asked through a branch, its
/// results are remembered and compared at commit in any order; a decision resting on their order belongs in a
/// projection.
/// </remarks>
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read through the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);
}
