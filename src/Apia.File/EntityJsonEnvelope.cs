namespace Apia.File;

/// <summary>Entity JSON made of the given functions.</summary>
public abstract class EntityJsonEnvelope<T>(Func<byte[], T> bodyAsEntity, Func<T, byte[]> entityAsBody) : IEntityJson<T>
{
    /// <summary>The entity JSON that behaves as the given one.</summary>
    public EntityJsonEnvelope(IEntityJson<T> inner) : this(inner.Entity, inner.Body) { }

    public T Entity(byte[] body) => bodyAsEntity(body);

    public byte[] Body(T entity) => entityAsBody(entity);
}
