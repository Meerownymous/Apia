namespace Apia.Test.Shared.Seeding;

/// <summary>Entities that belong to another entity, for example the posts of a user.</summary>
public interface IBelonging<T>
{
    /// <summary>The entities that belong to this owner.</summary>
    IPlantable Of(T owner);
}
