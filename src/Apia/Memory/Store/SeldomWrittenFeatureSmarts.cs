using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>Extensions that give the blueprint of an entity the seldom written feature.</summary>
public static class SeldomWrittenFeatureSmarts
{
    /// <summary>
    /// The given blueprint of an entity that is seldom written, whose reads a memory answers again until a commit writes it.
    /// </summary>
    public static EntityBlueprint<T> SeldomWritten<T>(this EntityBlueprint<T> blueprint) =>
        new(blueprint, new SeldomWrittenFeature());
}
