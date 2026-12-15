using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A projection warp that answers as the given function does.</summary>
public abstract class ProjectionWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, IScopes, Task<T>> termsAsResult
) : IProjectionWarp<TTerms, T>
{
    /// <summary>The warp that answers as the one given.</summary>
    public ProjectionWarpEnvelope(IProjectionWarp<TTerms, T> inner) : this(inner.Result) { }

    public Task<T> Result(TTerms terms, IRecall recall, IScopes scopes) => termsAsResult(terms, recall, scopes);
}
