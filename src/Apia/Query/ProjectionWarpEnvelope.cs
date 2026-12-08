using Apia.Memory;

namespace Apia.Query;

/// <summary>Answers as the given <see cref="IProjectionWarp{TQuery, T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ProjectionWarpEnvelope<TQuery, T> : IProjectionWarp<TQuery, T> where TQuery : IProjectionQuery<T>
{
    private readonly IProjectionWarp<TQuery, T> inner;

    /// <summary>Answers as the one given.</summary>
    public ProjectionWarpEnvelope(IProjectionWarp<TQuery, T> inner) => this.inner = inner;

    public IEnumerable<Type> ReadTypes() => inner.ReadTypes();

    public Task<T> Result(TQuery query, IRecall recall) => inner.Result(query, recall);
}
