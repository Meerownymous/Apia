using Apia.Memory.Entities;
using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>An aggregate warp that answers as the one given.</summary>
public abstract class AggregateWarpEnvelope<TQuery, T>(IAggregateWarp<TQuery, T> inner) : IAggregateWarp<TQuery, T> where TQuery : IAggregateQuery<T>
{
    public bool HoldsWithin(IScopes scopes) => inner.HoldsWithin(scopes);

    public IAsyncEnumerable<T> Results(TQuery query, IRecall recall, ICondition<T> condition) => inner.Results(query, recall, condition);
}
