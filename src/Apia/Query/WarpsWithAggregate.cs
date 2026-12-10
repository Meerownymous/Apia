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
    IAggregateWarp<TQuery, TResult> given
)
    : IWarps where TQuery : IAggregateQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        query is TQuery asked
            && condition is ICondition<TResult> stated
            && given.Results(asked, recall, stated) is IAsyncEnumerable<T> results
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(results)
            : inner.Results(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        inner.Result(query, recall);

    public IWarps WarpsWithin(IScopes scopes) =>
        given.HoldsWithin(scopes)
            ? new WarpsWithAggregate<TQuery, TResult>(
                inner.WarpsWithin(scopes),
                given
            )
            : inner.WarpsWithin(scopes);
}
