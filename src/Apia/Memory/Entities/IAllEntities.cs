namespace Apia.Memory.Entities;

/// <summary>The entities of all kinds.</summary>
public interface IAllEntities
{
    /// <summary>The entities of one kind.</summary>
    IEntities<T> Entities<T>();
}
