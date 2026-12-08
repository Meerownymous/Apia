namespace Apia.Memory.Branch;

/// <summary>Answers as the given <see cref="IEntitiesById{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class EntitiesByIdEnvelope<T> : IEntitiesById<T>
{
    private readonly IEntitiesById<T> inner;

    /// <summary>Answers as the one given.</summary>
    public EntitiesByIdEnvelope(IEntitiesById<T> inner) => this.inner = inner;

    public IReadOnlyDictionary<Guid, T> Entities() => inner.Entities();

    public void Hold(T entity) => inner.Hold(entity);

    public void Drop(Guid id) => inner.Drop(id);
}
