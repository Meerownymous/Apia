using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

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

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query) =>
        inner.ReadTypes(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query) =>
        query is TQuery
            ? OneOf<IEnumerable<Type>, None>.FromT0(given.ReadTypes())
            : inner.ReadTypes(query);
}
