namespace Apia.File;

/// <summary>Entities as JSON bytes, each on one line.</summary>
public interface IEntityJson<T>
{
    /// <summary>The entity that these bytes stand for.</summary>
    T Entity(byte[] body);

    /// <summary>The entity as bytes that fit on one line.</summary>
    byte[] Body(T entity);
}
