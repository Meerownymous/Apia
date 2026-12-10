using Apia.Memory.Store;

namespace Apia.Memory.Entities;

/// <summary>The entities of the given stores.</summary>
public sealed class AllStoredEntities(IStores stores) : IAllEntities
{
    public IEntities<T> Entities<T>() => new StoredEntities<T>(stores.Store<T>());
}
