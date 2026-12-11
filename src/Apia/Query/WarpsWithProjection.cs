using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps combined with one more projection warp; the one added last answers a query given twice.
/// </summary>
public sealed class WarpsWithProjection<TQuery, TResult>(
    IWarps inner,
    IProjectionWarp<TQuery, TResult> warp
)
    : IWarps where TQuery : IProjectionQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        inner.Results(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        query is TQuery ownQuery && warp.Result(ownQuery, recall) is Task<T> result
            ? OneOf<Task<T>, None>.FromT0(result)
            : inner.Result(query, recall);

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) =>
        inner.Bypasses(query, scopes);

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) =>
        query is TQuery && warp.Bypasses(scopes) || inner.Bypasses(query, scopes);
}
