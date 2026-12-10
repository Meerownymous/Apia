using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Envelope for AggregateQuery
/// </summary>
public abstract class AggregateQueryEnvelope<T>(Func<IRecall, IAsyncEnumerable<T>> inner) : IAggregateQuery<T>
{
    /// <summary>The query that answers as the one given.</summary>
    public AggregateQueryEnvelope(IAggregateQuery<T> inner) : this(inner.Results) { }

    public IAsyncEnumerable<T> Results(IRecall recall) => inner(recall);
}
