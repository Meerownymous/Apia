namespace Apia.Test.Shared.Seeding;

/// <summary>What belongs to an entity to start from, and takes from it what it needs to know.</summary>
public interface IBelonging<T>
{
    /// <summary>The entities that belong to this owner, ready to be planted.</summary>
    IPlantable Of(T owner);
}
