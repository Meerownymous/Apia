using Apia.Query;

namespace Apia.Composition;

/// <summary>
/// Fluent composition of <see cref="IWarps"/>: <c>new EmptyWarps().With(new PostgresUserFeed(store))</c>.
/// </summary>
public static class WarpSmarts
{
    /// <summary>
    /// These warps, extended by a backend's own answer to one aggregate query; the compiler ties the warp to
    /// its query and result type.
    /// </summary>
    public static IWarps With<TQuery, T>(this IWarps warps, IAggregateWarp<TQuery, T> given)
        where TQuery : IAggregateQuery<T>
        => new WarpsWithAggregate<TQuery, T>(warps, given);

    /// <summary>
    /// These warps, extended by a backend's own answer to one projection query; the compiler ties the warp to
    /// its query and result type.
    /// </summary>
    public static IWarps With<TQuery, T>(this IWarps warps, IProjectionWarp<TQuery, T> given)
        where TQuery : IProjectionQuery<T>
        => new WarpsWithProjection<TQuery, T>(warps, given);
}
