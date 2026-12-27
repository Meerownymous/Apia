using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that add unwarped filtering to a blueprint.</summary>
public static class UnwarpedFilteringFeatureSmarts
{
    /// <summary>Blueprint that allows conditions the backend cannot translate.</summary>
    // The app tests such a condition on each entity the backend gives.
    public static EntityBlueprint<T> AllowingUnwarpedFiltering<T>(this EntityBlueprint<T> blueprint) =>
        new AllowingUnwarpedFilteringBlueprint<T>(blueprint);
}
