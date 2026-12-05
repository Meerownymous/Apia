using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

/// <summary>The given warps, extended by a backend-specific implementation of one projection query.</summary>
public sealed class WarpsWithProjection<TQuery, TResult>(
    IWarps inner,
    IProjectionWarp<TQuery, TResult> given)
    : IWarps where TQuery : IProjectionQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IConditions conditions)
        => inner.Results(query, recall, conditions);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IConditions conditions)
        => query is TQuery asked && given.Result(asked, recall, conditions) is Task<T> result
            ? OneOf<Task<T>, None>.FromT0(result)
            : inner.Result(query, recall, conditions);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query)
        => inner.ReadTypes(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query)
        => query is TQuery
            ? OneOf<IEnumerable<Type>, None>.FromT0(given.ReadTypes())
            : inner.ReadTypes(query);
}
