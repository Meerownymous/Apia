using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>A recall that answers as the one given.</summary>
public abstract class RecallEnvelope(IRecall inner) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate<T>(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection<T>(query);

    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
