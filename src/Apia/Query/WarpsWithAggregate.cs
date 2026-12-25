using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>The given warps with one more aggregate warp, which answers ahead of them.</summary>
public sealed class WarpsWithAggregate<TTerms, TResult>(
    IWarps inner,
    IAggregateWarp<TTerms, TResult> warp
)
    : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        // A query meets every warp, and their terms and results alone tell which fits.
#pragma warning disable STRICT1022
        warp is IAggregateWarp<TTerms, T> fittingWarp
#pragma warning restore STRICT1022
            ? query.Results(fittingWarp, recall, scopes)
                .Match(
                    OneOf<IAsyncEnumerable<T>, None>.FromT0,
                    _ => inner.Results(query, recall, scopes)
                )
            : inner.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Result(query, recall, scopes);
}
