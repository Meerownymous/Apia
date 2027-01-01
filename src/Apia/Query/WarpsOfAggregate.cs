using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps that contain only one aggregate warp.</summary>
public sealed class WarpsOfAggregate<TTerms, TResult>(IAggregateWarp<TTerms, TResult> warp) : IWarps
{
    private readonly EmptyWarps noWarps = new();

    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
#pragma warning disable SNIP1022_ClassQuestion
        warp is IAggregateWarp<TTerms, T> fittingWarp
#pragma warning restore SNIP1022_ClassQuestion
            ? query.Results(fittingWarp, recall, scopes)
            : noWarps.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        noWarps.Result(query, recall, scopes);
}

/// <summary>Warps that contain only one warp: <c>new PostgresUserFeedWarp(documents).AsWarps()</c>.</summary>
public static partial class WarpSmarts
{
    /// <summary>Warps that contain only this aggregate warp.</summary>
    public static IWarps AsWarps<TTerms, T>(this IAggregateWarp<TTerms, T> warp) =>
        new WarpsOfAggregate<TTerms, T>(warp);
}
