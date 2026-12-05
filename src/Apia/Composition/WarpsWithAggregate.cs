using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

/// <summary>The given warps, extended by a backend-specific implementation of one aggregate query.</summary>
public sealed class WarpsWithAggregate<TQuery, TResult>(
    IWarps inner,
    IAggregateWarp<TQuery, TResult> given)
    : IWarps where TQuery : IAggregateQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IConditions conditions)
        => query is TQuery asked && given.Results(asked, recall, conditions) is IAsyncEnumerable<T> results
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(results)
            : inner.Results(query, recall, conditions);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IConditions conditions)
        => inner.Result(query, recall, conditions);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query)
        => query is TQuery
            ? OneOf<IEnumerable<Type>, None>.FromT0(given.ReadTypes())
            : inner.ReadTypes(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query)
        => inner.ReadTypes(query);
}
