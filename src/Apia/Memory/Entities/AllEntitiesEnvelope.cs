namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="IAllEntities"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class AllEntitiesEnvelope : IAllEntities
{
    private readonly IAllEntities inner;

    /// <summary>Answers as the one given.</summary>
    public AllEntitiesEnvelope(IAllEntities inner) => this.inner = inner;

    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
