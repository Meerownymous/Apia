namespace Apia.Identity;

/// <summary>The id an entity of type T is stored under.</summary>
public interface IIdentity<T>
{
    /// <summary>The id of the given entity.</summary>
    Guid Of(T entity);
}
