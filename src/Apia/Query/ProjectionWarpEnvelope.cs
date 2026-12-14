using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A projection warp that answers as the given function does and bypasses where the other says so.</summary>
public abstract class ProjectionWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, Task<T>> termsAsResult,
    Func<IScopes, bool> bypasses
) : IProjectionWarp<TTerms, T>
{
    /// <summary>The warp that answers as the one given.</summary>
    public ProjectionWarpEnvelope(IProjectionWarp<TTerms, T> inner) : this(inner.Result, inner.Bypasses) { }

    public bool Bypasses(IScopes scopes) => bypasses(scopes);

    public Task<T> Result(TTerms terms, IRecall recall) => termsAsResult(terms, recall);
}
