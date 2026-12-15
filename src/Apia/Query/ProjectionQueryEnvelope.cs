using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A projection query that answers as the one given.</summary>
public abstract class ProjectionQueryEnvelope<T>(IProjectionQuery<T> inner) : IProjectionQuery<T>
{
    /// <summary>A query that answers as the given function does; no warp answers it.</summary>
    public ProjectionQueryEnvelope(Func<IRecall, Task<T>> recallAsResult)
        : this(
            new WarplessQuery(recallAsResult)
        ) { }

    public Task<T> Result(IRecall recall) => inner.Result(recall);

    public OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall, IScopes scopes) =>
        inner.Result(warp, recall, scopes);

    /// <summary>A query that answers as the given function does, past every warp.</summary>
    private sealed class WarplessQuery(Func<IRecall, Task<T>> recallAsResult) : IProjectionQuery<T>
    {
        public Task<T> Result(IRecall recall) => recallAsResult(recall);

        public OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall, IScopes scopes) =>
            new None(typeof(TTerms));
    }
}
