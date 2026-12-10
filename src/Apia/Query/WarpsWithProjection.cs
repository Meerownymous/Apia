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
    IProjectionWarp<TQuery, TResult> given
)
    : IWarps where TQuery : IProjectionQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        inner.Results(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        query is TQuery asked && given.Result(asked, recall) is Task<T> result
            ? OneOf<Task<T>, None>.FromT0(result)
            : inner.Result(query, recall);

    public IWarps WarpsWithin(IScopes scopes) =>
        given.HoldsWithin(scopes)
            ? new WarpsWithProjection<TQuery, TResult>(
                inner.WarpsWithin(scopes),
                given
            )
            : inner.WarpsWithin(scopes);
}
