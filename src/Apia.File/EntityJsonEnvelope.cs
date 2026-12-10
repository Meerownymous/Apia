namespace Apia.File;

/// <summary>Entity JSON that answers as the one given.</summary>
public abstract class EntityJsonEnvelope<T>(IEntityJson<T> inner) : IEntityJson<T>
{
    public T Entity(byte[] body) => inner.Entity(body);

    public byte[] Body(T entity) => inner.Body(entity);
}
