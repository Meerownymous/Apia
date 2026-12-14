using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps combined with one more projection warp; the one added last answers a query given twice.
/// </summary>
public sealed class WarpsWithProjection<TTerms, TResult>(
    IWarps inner,
    IProjectionWarp<TTerms, TResult> warp
)
    : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        inner.Results(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        (warp is IProjectionWarp<TTerms, T> fitting
            ? WarpedResult(query, fitting, recall)
            : new None(typeof(TTerms))
        ).Match(
            OneOf<Task<T>, None>.FromT0,
            _ => inner.Result(query, recall)
        );

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) =>
        inner.Bypasses(query, scopes);

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) =>
        warp is IProjectionWarp<TTerms, T> fitting &&
        (query is TTerms && fitting.Bypasses(scopes) || query.Bypasses(fitting, scopes)) ||
        inner.Bypasses(query, scopes);

    /// <summary>
    /// The result the warp gives for the query: for the query itself where it asks with no values, else for the terms
    /// it hands.
    /// </summary>
    private static OneOf<Task<T>, None> WarpedResult<T>(
        IProjectionQuery<T> query,
        IProjectionWarp<TTerms, T> fitting,
        IRecall recall
    ) =>
        query is TTerms own
            ? OneOf<Task<T>, None>.FromT0(
                fitting.Result(own, recall)
            )
            : query.Result(fitting, recall);
}
