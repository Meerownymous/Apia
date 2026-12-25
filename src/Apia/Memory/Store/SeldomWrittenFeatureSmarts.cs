using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that mark an entity as seldom written.</summary>
public static class SeldomWrittenFeatureSmarts
{
    /// <summary>Blueprint whose store remembers all its entities until one changes.</summary>
    public static EntityBlueprint<T> SeldomWritten<T>(this EntityBlueprint<T> blueprint) =>
        new(blueprint, new SeldomWrittenFeature());
}
