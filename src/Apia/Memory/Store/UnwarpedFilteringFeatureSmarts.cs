using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that add unwarped filtering to a blueprint.</summary>
public static class UnwarpedFilteringFeatureSmarts
{
    /// <summary>Blueprint that allows conditions the backend cannot translate.</summary>
    // The app checks these conditions on each entity the backend returns. The result is an EntityBlueprint, so that the
    // next call can follow.
#pragma warning disable SNIP1025_InstantiatingSmart
    public static EntityBlueprint<T> AllowingUnwarpedFiltering<T>(this EntityBlueprint<T> blueprint) =>
        new(blueprint, new UnwarpedFilteringFeature());
#pragma warning restore SNIP1025_InstantiatingSmart
}
