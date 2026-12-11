using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps combined with one more aggregate warp; the one added last answers a query given twice.
/// </summary>
public sealed class WarpsWithAggregate<TQuery, TResult>(
    IWarps inner,
    IAggregateWarp<TQuery, TResult> warp
)
    : IWarps where TQuery : IAggregateQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        query is TQuery ownQuery
            && condition is ICondition<TResult> resultCondition
            && warp.Results(ownQuery, recall, resultCondition) is IAsyncEnumerable<T> results
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(results)
            : inner.Results(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        inner.Result(query, recall);

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) =>
        query is TQuery && warp.Bypasses(scopes) || inner.Bypasses(query, scopes);

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) =>
        inner.Bypasses(query, scopes);
}
