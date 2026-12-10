using Apia.Memory;

namespace Apia.Query;

/// <summary>A projection warp that answers as the one given.</summary>
public abstract class ProjectionWarpEnvelope<TQuery, T>(IProjectionWarp<TQuery, T> inner) : IProjectionWarp<TQuery, T> where TQuery : IProjectionQuery<T>
{
    public IEnumerable<Type> ReadTypes() => inner.ReadTypes();

    public Task<T> Result(TQuery query, IRecall recall) => inner.Result(query, recall);
}
