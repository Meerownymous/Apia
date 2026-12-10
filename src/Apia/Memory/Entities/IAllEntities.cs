namespace Apia.Memory.Entities;

/// <summary>All that a recall can read.</summary>
public interface IAllEntities
{
    /// <summary>The entities of one name.</summary>
    IEntities<T> Entities<T>();
}
