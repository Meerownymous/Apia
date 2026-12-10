using Apia.Memory;

namespace Apia.Query;

/// <summary>An aggregate query that answers as the given function does.</summary>
public abstract class AggregateQueryEnvelope<T>(Func<IRecall, IAsyncEnumerable<T>> recallAsResults) : IAggregateQuery<T>
{
    /// <summary>The query that answers as the one given.</summary>
    public AggregateQueryEnvelope(IAggregateQuery<T> inner) : this(inner.Results) { }

    public IAsyncEnumerable<T> Results(IRecall recall) => recallAsResults(recall);
}
