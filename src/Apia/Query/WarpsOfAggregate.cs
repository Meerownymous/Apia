using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps made of one aggregate warp.</summary>
public sealed class WarpsOfAggregate<TTerms, TResult>(IAggregateWarp<TTerms, TResult> warp) : IWarps
{
    private readonly EmptyWarps noWarps = new();

    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        // A query is offered every warp, and only the types of the terms and results tell which one fits.
#pragma warning disable STRICT1022
        warp is IAggregateWarp<TTerms, T> fittingWarp
#pragma warning restore STRICT1022
            ? query.Results(fittingWarp, recall, scopes)
            : noWarps.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        noWarps.Result(query, recall, scopes);
}
