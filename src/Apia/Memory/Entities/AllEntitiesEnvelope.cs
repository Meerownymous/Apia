namespace Apia.Memory.Entities;

/// <summary>The entities of all kinds, which behave as the given ones.</summary>
public abstract class AllEntitiesEnvelope(IAllEntities inner) : IAllEntities
{
    public IEntities<T> Entities<T>() => inner.Entities<T>();
}
