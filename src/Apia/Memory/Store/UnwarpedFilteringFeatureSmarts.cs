using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that give the blueprint of an entity the feature of unwarped filtering.</summary>
public static class UnwarpedFilteringFeatureSmarts
{
    /// <summary>The given blueprint of an entity, whose reads, unwarped, test in the app what the backend cannot translate.</summary>
    public static EntityBlueprint<T> AllowingUnwarpedFiltering<T>(this EntityBlueprint<T> blueprint) =>
        new(blueprint, new UnwarpedFilteringFeature());
}
