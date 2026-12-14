namespace Apia.Query;

/// <summary>
/// Fluent composition of <see cref="IWarps"/>: <c>new EmptyWarps().With(new PostgresUserFeedWarp(store))</c>.
/// </summary>
public static class WarpSmarts
{
    /// <summary>These warps, extended by one aggregate warp.</summary>
    public static IWarps With<TTerms, T>(this IWarps warps, IAggregateWarp<TTerms, T> given) =>
        new WarpsWithAggregate<TTerms, T>(warps, given);

    /// <summary>These warps, extended by one projection warp.</summary>
    public static IWarps With<TTerms, T>(this IWarps warps, IProjectionWarp<TTerms, T> given) =>
        new WarpsWithProjection<TTerms, T>(warps, given);
}
