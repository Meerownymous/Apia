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
            new TermedProjectionQuery<Terms, T>(
                new Terms(),
                (_, recall) => recallAsResult(recall)
            )
        ) { }

    public Task<T> Result(IRecall recall) => inner.Result(recall);

    public OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall, IScopes scopes) =>
        inner.Result(warp, recall, scopes);

    /// <summary>The terms of a query without values, which no warp can name.</summary>
    private sealed record Terms;
}
