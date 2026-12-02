namespace Apia.File;

/// <summary>An entity of type T as the bytes of one line of its type's file hold it.</summary>
public interface IEntityJson<T> where T : notnull
{
    /// <summary>The entity these bytes hold.</summary>
    T Entity(byte[] body);

    /// <summary>The bytes an entity is held as, on one line, so that a line is one whole entity.</summary>
    byte[] Body(T entity);
}
