namespace Apia.Memory.Entities;

/// <summary>Entities of all kinds.</summary>
public interface IAllEntities
{
    /// <summary>Entities of one kind.</summary>
    IEntities<T> Entities<T>();
}
