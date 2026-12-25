namespace Apia.Memory.Entities;

/// <summary>Entities of all kinds that behave as the given ones.</summary>
public abstract class AllEntitiesEnvelope(IAllEntities inner) : IAllEntities
{
    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
