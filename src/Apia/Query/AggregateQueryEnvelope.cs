using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>An aggregate query that answers as the one given.</summary>
public abstract class AggregateQueryEnvelope<T>(IAggregateQuery<T> inner) : IAggregateQuery<T>
{
    /// <summary>The query that answers as the given function does, made for no warp.</summary>
    public AggregateQueryEnvelope(Func<IRecall, IAsyncEnumerable<T>> recallAsResults)
        : this(
            new AsAggregateQuery<T>(recallAsResults)
        ) { }

    public IAsyncEnumerable<T> Results(IRecall recall) => inner.Results(recall);

    public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
        IAggregateWarp<TTerms, T> warp,
        IRecall recall,
        ICondition<T> condition
    ) =>
        inner.Results(warp, recall, condition);

    public bool Bypasses<TTerms>(IAggregateWarp<TTerms, T> warp, IScopes scopes) => inner.Bypasses(warp, scopes);
}
