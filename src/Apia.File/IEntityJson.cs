namespace Apia.File;

/// <summary>Entities as JSON bytes, each on one line.</summary>
public interface IEntityJson<T>
{
    /// <summary>Entity that these bytes stand for.</summary>
    T Entity(byte[] body);

    /// <summary>Entity as bytes on one line.</summary>
    byte[] Body(T entity);
}
