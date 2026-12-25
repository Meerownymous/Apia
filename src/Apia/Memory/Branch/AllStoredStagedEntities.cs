using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>Entities of the stores, with the staged changes applied.</summary>
public sealed class AllStoredStagedEntities(IStores stores, IStagings stagings) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        stagings.Staging<T>()
            .Entities(stores.Store<T>());
}
