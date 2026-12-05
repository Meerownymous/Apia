using Apia.Query;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="IWarps"/>, tying each query to the type it returns.</summary>
public static class WarpSmarts
{
    /// <summary>These warps, extended by a backend-specific implementation of one aggregate query.</summary>
    public static IWarps With<TQuery, T>(this IWarps warps, IAggregateWarp<TQuery, T> given)
        where TQuery : IAggregateQuery<T>
        => new WarpsWithAggregate<TQuery, T>(warps, given);

    /// <summary>These warps, extended by a backend-specific implementation of one projection query.</summary>
    public static IWarps With<TQuery, T>(this IWarps warps, IProjectionWarp<TQuery, T> given)
        where TQuery : IProjectionQuery<T>
        => new WarpsWithProjection<TQuery, T>(warps, given);
}
