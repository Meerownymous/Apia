using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps combined with one more aggregate warp; the one added last answers a query given twice.
/// </summary>
public sealed class WarpsWithAggregate<TTerms, TResult>(
    IWarps inner,
    IAggregateWarp<TTerms, TResult> warp
)
    : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        (warp is IAggregateWarp<TTerms, T> fitting
            ? WarpedResults(query, fitting, recall, condition)
            : new None(typeof(TTerms))
        ).Match(
            OneOf<IAsyncEnumerable<T>, None>.FromT0,
            _ => inner.Results(query, recall, condition)
        );

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        inner.Result(query, recall);

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) =>
        warp is IAggregateWarp<TTerms, T> fitting &&
        (query is TTerms && fitting.Bypasses(scopes) || query.Bypasses(fitting, scopes)) ||
        inner.Bypasses(query, scopes);

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) =>
        inner.Bypasses(query, scopes);

    /// <summary>
    /// The results the warp gives for the query: for the query itself where it asks with no values, else for the
    /// terms it hands.
    /// </summary>
    private static OneOf<IAsyncEnumerable<T>, None> WarpedResults<T>(
        IAggregateQuery<T> query,
        IAggregateWarp<TTerms, T> fitting,
        IRecall recall,
        ICondition<T> condition
    ) =>
        query is TTerms own
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(
                fitting.Results(own, recall, condition)
            )
            : query.Results(fitting, recall, condition);
}
