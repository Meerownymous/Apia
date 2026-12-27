using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that add unwarped filtering to a blueprint.</summary>
public static class UnwarpedFilteringFeatureSmarts
{
    /// <summary>Blueprint that allows conditions the backend cannot translate.</summary>
    // The app tests such a condition on each entity the backend gives.
    // It answers an EntityBlueprint, so that the next one can follow.
#pragma warning disable STRICT1025
    public static EntityBlueprint<T> AllowingUnwarpedFiltering<T>(this EntityBlueprint<T> blueprint) =>
        new(blueprint, new UnwarpedFilteringFeature());
#pragma warning restore STRICT1025
}
