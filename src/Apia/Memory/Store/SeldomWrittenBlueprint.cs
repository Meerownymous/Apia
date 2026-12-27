using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Blueprint whose store remembers all its entities until one changes.</summary>
public sealed class SeldomWrittenBlueprint<TEntity>(EntityBlueprint<TEntity> blueprint)
    : EntityBlueprint<TEntity>(blueprint, new SeldomWrittenFeature());
