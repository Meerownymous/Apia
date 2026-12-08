namespace Apia.Memory.Entities;

/// <summary>The entities a memory reads through, asked per entity type.</summary>
public interface IEntitiesByType
{
    /// <summary>Read access to the entities of type T.</summary>
    IEntities<T> Entities<T>();
}
