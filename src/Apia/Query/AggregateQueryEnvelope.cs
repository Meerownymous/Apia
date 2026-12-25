using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>An aggregate query that behaves as the given one.</summary>
public abstract class AggregateQueryEnvelope<T>(IAggregateQuery<T> inner) : IAggregateQuery<T>
{
    /// <summary>A query that the given function answers, without a warp.</summary>
    public AggregateQueryEnvelope(Func<IRecall, IAsyncEnumerable<T>> recallAsResults)
        : this(
            new WarplessQuery(recallAsResults)
        ) { }

    public IAsyncEnumerable<T> Results(IRecall recall) => inner.Results(recall);

    public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(IAggregateWarp<TTerms, T> warp, IRecall recall, IScopes scopes) =>
        inner.Results(warp, recall, scopes);

    /// <summary>A query that the given function answers, without a warp.</summary>
    private sealed class WarplessQuery(Func<IRecall, IAsyncEnumerable<T>> recallAsResults) : IAggregateQuery<T>
    {
        public IAsyncEnumerable<T> Results(IRecall recall) => recallAsResults(recall);

        public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(IAggregateWarp<TTerms, T> warp, IRecall recall, IScopes scopes) =>
            new None(typeof(TTerms));
    }
}
