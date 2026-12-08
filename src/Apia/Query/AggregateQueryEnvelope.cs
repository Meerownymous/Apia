using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Envelope for AggregateQuery
/// </summary>
public abstract class AggregateQueryEnvelope<T> : IAggregateQuery<T>
{
    private readonly Func<IRecall, IAsyncEnumerable<T>> inner;

    /// <summary>The query that answers as the given lambda does.</summary>
    public AggregateQueryEnvelope(Func<IRecall, IAsyncEnumerable<T>> inner) => this.inner = inner;

    /// <summary>The query that answers as the one given.</summary>
    public AggregateQueryEnvelope(IAggregateQuery<T> inner) : this(inner.Results) { }

    public IAsyncEnumerable<T> Results(IRecall recall) => inner(recall);
}
