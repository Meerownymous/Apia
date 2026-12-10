using Apia.Query;

namespace Apia.Composition;

/// <summary>
/// Fluent composition of <see cref="IWarps"/>: <c>new EmptyWarps().With(new PostgresUserFeedWarp(store))</c>.
/// </summary>
public static class WarpSmarts
{
    /// <summary>These warps, extended by one aggregate warp, which the compiler ties to its query and result type.</summary>
    public static IWarps With<TQuery, T>(this IWarps warps, IAggregateWarp<TQuery, T> given)
        where TQuery : IAggregateQuery<T> =>
        new WarpsWithAggregate<TQuery, T>(warps, given);

    /// <summary>These warps, extended by one projection warp, which the compiler ties to its query and result type.</summary>
    public static IWarps With<TQuery, T>(this IWarps warps, IProjectionWarp<TQuery, T> given)
        where TQuery : IProjectionQuery<T> =>
        new WarpsWithProjection<TQuery, T>(warps, given);
}
