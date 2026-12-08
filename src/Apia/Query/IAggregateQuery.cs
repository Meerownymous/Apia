using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A question with many answers, carrying its own implementation so that it runs unchanged on every backend.
/// </summary>
/// <remarks>
/// Write it as a class wearing <see cref="AggregateQueryEnvelope{T}"/>, keep its values private and read only
/// through the recall it is given. Feeds and listings are aggregates. Ask it through
/// <c>recall.Aggregate(query)</c>, or <c>branch.Aggregate(query)</c> in one call. A slow backend gets its own answer through an
/// <see cref="IAggregateWarp{TQuery,T}"/>.
/// </remarks>
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read through the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);
}
