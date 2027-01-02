namespace Apia.File;

/// <summary>Entities as bytes.</summary>
public interface IEntityFormat<T>
{
    /// <summary>Entity stored in these bytes.</summary>
    T Entity(byte[] body);

    /// <summary>Entity as bytes.</summary>
    byte[] Body(T entity);
}
