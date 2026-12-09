using Apia.Memory.Store;

namespace Apia.Memory.Entities;

/// <summary>The entities of a memory, read straight from its stores.</summary>
public sealed class StoredAllEntities(IStores stores) : IAllEntities
{
    public IEntities<T> Entities<T>() => new StoredEntities<T>(stores.Store<T>());
}
