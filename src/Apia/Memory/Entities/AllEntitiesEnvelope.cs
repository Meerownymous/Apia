namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="IAllEntities"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class AllEntitiesEnvelope(IAllEntities inner) : IAllEntities
{
    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
