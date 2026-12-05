using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

/// <summary>
/// The given warps, extended by a backend's own answer to one aggregate query; reached through <c>With</c>, and
/// the warp added last answers a query type given twice.
/// </summary>
public sealed class WarpsWithAggregate<TQuery, TResult>(
    IWarps inner,
    IAggregateWarp<TQuery, TResult> given)
    : IWarps where TQuery : IAggregateQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall)
        => query is TQuery asked && given.Results(asked, recall) is IAsyncEnumerable<T> results
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(results)
            : inner.Results(query, recall);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
        => inner.Result(query, recall);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query)
        => query is TQuery
            ? OneOf<IEnumerable<Type>, None>.FromT0(given.ReadTypes())
            : inner.ReadTypes(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query)
        => inner.ReadTypes(query);
}
