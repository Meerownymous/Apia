namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="IEntitiesByType"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class EntitiesByTypeEnvelope : IEntitiesByType
{
    private readonly IEntitiesByType inner;

    /// <summary>Answers as the one given.</summary>
    public EntitiesByTypeEnvelope(IEntitiesByType inner) => this.inner = inner;

    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
