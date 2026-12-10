namespace Apia.Memory.Entities;

/// <summary>The entities of every type.</summary>
public interface IAllEntities
{
    /// <summary>The entities of type T.</summary>
    IEntities<T> Entities<T>();
}
