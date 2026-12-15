using Apia.Memory;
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
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        warp is IAggregateWarp<TTerms, T> fittingWarp
            ? query.Results(fittingWarp, recall, scopes)
                .Match(
                    OneOf<IAsyncEnumerable<T>, None>.FromT0,
                    _ => inner.Results(query, recall, scopes)
                )
            : inner.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Result(query, recall, scopes);
}
