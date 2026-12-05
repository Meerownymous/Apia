using Apia.Query;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="IOverrides"/>, tying each query to the type it returns.</summary>
public static class OverrideSmarts
{
    /// <summary>These overrides, extended by a backend-specific implementation of one aggregate query.</summary>
    public static IOverrides With<TQuery, T>(this IOverrides overrides, IAggregateOverride<TQuery, T> given)
        where TQuery : IAggregateQuery<T>
        => new OverridesWithAggregate<TQuery, T>(overrides, given);

    /// <summary>These overrides, extended by a backend-specific implementation of one projection query.</summary>
    public static IOverrides With<TQuery, T>(this IOverrides overrides, IProjectionOverride<TQuery, T> given)
        where TQuery : IProjectionQuery<T>
        => new OverridesWithProjection<TQuery, T>(overrides, given);
}
