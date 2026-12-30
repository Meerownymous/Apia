namespace Apia.Query;

/// <summary>Warps that contain only one warp: <c>new PostgresUserFeedWarp(documents).AsWarps()</c>.</summary>
public static class WarpSmarts
{
    /// <summary>Warps that contain only this aggregate warp.</summary>
    public static IWarps AsWarps<TTerms, T>(this IAggregateWarp<TTerms, T> warp) =>
        new WarpsOfAggregate<TTerms, T>(warp);

    /// <summary>Warps that contain only this projection warp.</summary>
    public static IWarps AsWarps<TTerms, T>(this IProjectionWarp<TTerms, T> warp) =>
        new WarpsOfProjection<TTerms, T>(warp);
}
