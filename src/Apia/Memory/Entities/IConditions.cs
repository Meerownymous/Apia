namespace Apia.Memory.Entities;

/// <summary>The conditions entities are read under, one per entity type.</summary>
public interface IConditions
{
    /// <summary>The condition every entity of type T read here satisfies; it admits every entity where nothing narrows the type.</summary>
    ICondition<T> Condition<T>();
}
