using Apia.Memory.Entities;
using Apia.Memory;

namespace Apia.Query;

/// <summary>An aggregate warp that answers as the one given.</summary>
public abstract class AggregateWarpEnvelope<TQuery, T>(IAggregateWarp<TQuery, T> inner) : IAggregateWarp<TQuery, T> where TQuery : IAggregateQuery<T>
{
    public IEnumerable<Type> ReadTypes() => inner.ReadTypes();

    public IAsyncEnumerable<T> Results(TQuery query, IRecall recall, ICondition<T> condition) => inner.Results(query, recall, condition);
}
