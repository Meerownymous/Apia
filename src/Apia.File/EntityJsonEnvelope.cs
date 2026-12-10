namespace Apia.File;

/// <summary>Answers as the given <see cref="IEntityJson{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class EntityJsonEnvelope<T> : IEntityJson<T>
{
    private readonly IEntityJson<T> inner;

    /// <summary>Answers as the one given.</summary>
    public EntityJsonEnvelope(IEntityJson<T> inner) => this.inner = inner;

    public T Entity(byte[] body) => inner.Entity(body);

    public byte[] Body(T entity) => inner.Body(entity);
}
