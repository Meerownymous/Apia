namespace Apia.Memory.Entities;

/// <summary>All entities.</summary>
public interface IAllEntities
{
    /// <summary>The ones among them that are a T.</summary>
    IEntities<T> Entities<T>();
}
