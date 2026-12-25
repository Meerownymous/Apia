using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A projection warp whose result the given function gives.</summary>
public abstract class ProjectionWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, IScopes, Task<T>> result
) : IProjectionWarp<TTerms, T>
{
    /// <summary>The warp that behaves as the given one.</summary>
    public ProjectionWarpEnvelope(IProjectionWarp<TTerms, T> inner) : this(inner.Result) { }

    public Task<T> Result(TTerms terms, IRecall recall, IScopes scopes) => result(terms, recall, scopes);
}
