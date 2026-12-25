using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>The given warps with one more projection warp, which is asked first.</summary>
public sealed class WarpsWithProjection<TTerms, TResult>(
    IWarps inner,
    IProjectionWarp<TTerms, TResult> warp
)
    : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        // A query is offered every warp, and only the types of the terms and results tell which one fits.
#pragma warning disable STRICT1022
        warp is IProjectionWarp<TTerms, T> fittingWarp
#pragma warning restore STRICT1022
            ? query.Result(fittingWarp, recall, scopes)
                .Match(
                    OneOf<Task<T>, None>.FromT0,
                    _ => inner.Result(query, recall, scopes)
                )
            : inner.Result(query, recall, scopes);
}
