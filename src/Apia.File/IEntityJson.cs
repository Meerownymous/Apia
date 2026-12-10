namespace Apia.File;

/// <summary>Entities as bytes, each on one line.</summary>
public interface IEntityJson<T>
{
    /// <summary>The entity these bytes hold.</summary>
    T Entity(byte[] body);

    /// <summary>The bytes an entity is held as, fitting on one line.</summary>
    byte[] Body(T entity);
}
