namespace Apia.File;

/// <summary>Entity JSON that answers as the given functions do.</summary>
public abstract class EntityJsonEnvelope<T>(Func<byte[], T> bodyAsEntity, Func<T, byte[]> entityAsBody) : IEntityJson<T>
{
    /// <summary>The entity JSON that answers as the one given.</summary>
    public EntityJsonEnvelope(IEntityJson<T> inner) : this(inner.Entity, inner.Body) { }

    public T Entity(byte[] body) => bodyAsEntity(body);

    public byte[] Body(T entity) => entityAsBody(entity);
}
