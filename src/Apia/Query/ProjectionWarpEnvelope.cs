using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A projection warp that answers as the one given.</summary>
public abstract class ProjectionWarpEnvelope<TQuery, T>(IProjectionWarp<TQuery, T> inner) : IProjectionWarp<TQuery, T> where TQuery : IProjectionQuery<T>
{
    public bool HoldsWithin(IScopes scopes) => inner.HoldsWithin(scopes);

    public Task<T> Result(TQuery query, IRecall recall) => inner.Result(query, recall);
}
