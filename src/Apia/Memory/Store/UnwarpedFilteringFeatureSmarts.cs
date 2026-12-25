using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that give the blueprint of an entity the feature of unwarped filtering.</summary>
public static class UnwarpedFilteringFeatureSmarts
{
    /// <summary>The given blueprint, which allows conditions that the backend cannot translate.</summary>
    // The app tests such a condition on each entity that the backend gives.
    public static EntityBlueprint<T> AllowingUnwarpedFiltering<T>(this EntityBlueprint<T> blueprint) =>
        new(blueprint, new UnwarpedFilteringFeature());
}
