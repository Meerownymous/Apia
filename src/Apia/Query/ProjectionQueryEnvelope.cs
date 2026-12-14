using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A projection query that answers as the one given.</summary>
public abstract class ProjectionQueryEnvelope<T>(IProjectionQuery<T> inner) : IProjectionQuery<T>
{
    /// <summary>The query that answers as the given function does, made for no warp.</summary>
    public ProjectionQueryEnvelope(Func<IRecall, Task<T>> recallAsResult)
        : this(
            new AsProjectionQuery<T>(recallAsResult)
        ) { }

    public Task<T> Result(IRecall recall) => inner.Result(recall);

    public OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall) =>
        inner.Result(warp, recall);

    public bool Bypasses<TTerms>(IProjectionWarp<TTerms, T> warp, IScopes scopes) => inner.Bypasses(warp, scopes);
}
