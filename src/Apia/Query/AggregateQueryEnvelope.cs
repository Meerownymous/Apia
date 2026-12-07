using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Envelope for AggregateQuery
/// </summary>
public abstract class AggregateQueryEnvelope<T> : IAggregateQuery<T>
{
    private readonly IAggregateQuery<T> inner;

    /// <summary>The query that answers as the one given.</summary>
    public AggregateQueryEnvelope(IAggregateQuery<T> inner) => this.inner = inner;

    public IAsyncEnumerable<T> Results(IRecall recall) => inner.Results(recall);
}
