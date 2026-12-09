namespace Apia.Memory.Entities;

/// <summary>All entities a memory reads through, the ones of each entity type asked by name.</summary>
public interface IAllEntities
{
    /// <summary>Read access to the entities of type T.</summary>
    IEntities<T> Entities<T>();
}
