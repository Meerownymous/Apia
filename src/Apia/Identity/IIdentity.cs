namespace Apia.Identity;

/// <summary>The id of an entity.</summary>
public interface IIdentity<T>
{
    /// <summary>The id of the given entity, which stays the same for the entity's life and is never all zeroes.</summary>
    Guid Of(T entity);
}
