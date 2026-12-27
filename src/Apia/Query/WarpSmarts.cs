namespace Apia.Query;

/// <summary>Warps made of one warp: <c>new PostgresUserFeedWarp(documents).AsWarps()</c>.</summary>
public static class WarpSmarts
{
    /// <summary>Warps made of this aggregate warp.</summary>
    public static IWarps AsWarps<TTerms, T>(this IAggregateWarp<TTerms, T> warp) =>
        new WarpsOfAggregate<TTerms, T>(warp);

    /// <summary>Warps made of this projection warp.</summary>
    public static IWarps AsWarps<TTerms, T>(this IProjectionWarp<TTerms, T> warp) =>
        new WarpsOfProjection<TTerms, T>(warp);
}
