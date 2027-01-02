namespace Apia.File;

/// <summary>Entity format made of functions.</summary>
public abstract class EntityFormatEnvelope<T>(Func<byte[], T> bodyAsEntity, Func<T, byte[]> entityAsBody) : IEntityFormat<T>
{
    /// <summary>Entity format that behaves like the given one.</summary>
    public EntityFormatEnvelope(IEntityFormat<T> inner) : this(inner.Entity, inner.Body) { }

    public T Entity(byte[] body) => bodyAsEntity(body);

    public byte[] Body(T entity) => entityAsBody(entity);
}
