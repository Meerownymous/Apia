namespace Apia.Memory.Entities;

/// <summary>All entities, answering as the ones given.</summary>
public abstract class AllEntitiesEnvelope(IAllEntities inner) : IAllEntities
{
    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
