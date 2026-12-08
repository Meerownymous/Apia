using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>Answers as the given <see cref="IRecall"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class RecallEnvelope : IRecall
{
    private readonly IRecall inner;

    /// <summary>Answers as the one given.</summary>
    public RecallEnvelope(IRecall inner) => this.inner = inner;

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate<T>(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection<T>(query);

    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
