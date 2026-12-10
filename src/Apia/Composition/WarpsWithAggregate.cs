using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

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

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query) =>
        query is TQuery
            ? OneOf<IEnumerable<Type>, None>.FromT0(given.ReadTypes())
            : inner.ReadTypes(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query) =>
        inner.ReadTypes(query);
}
