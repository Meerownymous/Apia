using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Blueprint that allows conditions the backend cannot translate.</summary>
// The app tests such a condition on each entity the backend gives.
public sealed class AllowingUnwarpedFilteringBlueprint<TEntity>(EntityBlueprint<TEntity> blueprint)
    : EntityBlueprint<TEntity>(blueprint, new UnwarpedFilteringFeature());
