namespace Apia.Test.Shared.Seeding;

/// <summary>What belongs to an entity.</summary>
public interface IBelonging<T>
{
    /// <summary>The entities that belong to this owner.</summary>
    IPlantable Of(T owner);
}
