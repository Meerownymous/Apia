using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps combined with one more aggregate warp; the one added last answers a query given twice.
/// </summary>
public sealed class WarpsWithAggregate<TTerms, TResult>(
    IWarps inner,
    IAggregateWarp<TTerms, TResult> warp
)
    : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        warp is IAggregateWarp<TTerms, T> fittingWarp
            ? query.Results(fittingWarp, recall, condition)
                .Match(
                    OneOf<IAsyncEnumerable<T>, None>.FromT0,
                    _ => inner.Results(query, recall, condition)
                )
            : inner.Results(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        inner.Result(query, recall);

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) =>
        warp is IAggregateWarp<TTerms, T> fittingWarp && query.Bypasses(fittingWarp, scopes) ||
        inner.Bypasses(query, scopes);

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) =>
        inner.Bypasses(query, scopes);
}
