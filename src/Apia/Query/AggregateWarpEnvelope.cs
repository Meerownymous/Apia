using Apia.Memory.Entities;
using Apia.Memory;

namespace Apia.Query;

/// <summary>Answers as the given <see cref="IAggregateWarp{TQuery, T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class AggregateWarpEnvelope<TQuery, T> : IAggregateWarp<TQuery, T> where TQuery : IAggregateQuery<T>
{
    private readonly IAggregateWarp<TQuery, T> inner;

    /// <summary>Answers as the one given.</summary>
    public AggregateWarpEnvelope(IAggregateWarp<TQuery, T> inner) => this.inner = inner;

    public IEnumerable<Type> ReadTypes() => inner.ReadTypes();

    public IAsyncEnumerable<T> Results(TQuery query, IRecall recall, ICondition<T> condition) => inner.Results(query, recall, condition);
}
