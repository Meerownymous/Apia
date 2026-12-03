using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Composition;

/// <summary>The given overrides, extended by a backend-specific implementation of one projection query.</summary>
public sealed class OverridesWithProjection<TQuery, TResult>(
    IOverrides inner,
    IProjectionOverride<TQuery, TResult> given)
    : IOverrides where TQuery : IProjectionQuery<TResult>
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IMemory memory)
        => inner.Results(query, memory);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IMemory memory)
        => query is TQuery asked && given.Result(asked, memory) is Task<T> result
            ? OneOf<Task<T>, None>.FromT0(result)
            : inner.Result(query, memory);
}
