using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps that contain only one projection warp.</summary>
public sealed class WarpsOfProjection<TTerms, TResult>(IProjectionWarp<TTerms, TResult> warp) : IWarps
{
    private readonly EmptyWarps noWarps = new();

    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        noWarps.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
#pragma warning disable SNIP1022_ClassQuestion
        warp is IProjectionWarp<TTerms, T> fittingWarp
#pragma warning restore SNIP1022_ClassQuestion
            ? query.Result(fittingWarp, recall, scopes)
            : noWarps.Result(query, recall, scopes);
}

public static partial class WarpSmarts
{
    /// <summary>Warps that contain only this projection warp.</summary>
    public static IWarps AsWarps<TTerms, T>(this IProjectionWarp<TTerms, T> warp) =>
        new WarpsOfProjection<TTerms, T>(warp);
}
