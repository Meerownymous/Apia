using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

/// <summary>The given overrides, extended by a backend-specific implementation of one aggregate query.</summary>
public sealed class OverridesWithAggregate<TQuery, TResult>(
    IOverrides inner,
    IAggregateOverride<TQuery, TResult> given)
    : IOverrides where TQuery : IAggregateQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall)
        => query is TQuery asked && given.Results(asked, recall) is IAsyncEnumerable<T> results
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(results)
            : inner.Results(query, recall);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
        => inner.Result(query, recall);
}
