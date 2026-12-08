using Apia.Memory.Store;

namespace Apia.Memory.Entities;

/// <summary>The entities of a memory, read straight from its stores.</summary>
public sealed class StoredEntitiesByType(IStores stores) : IEntitiesByType
{
    public IEntities<T> Entities<T>() => new StoredEntities<T>(stores.Store<T>());
}
