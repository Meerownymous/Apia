using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>The entities of the given stores, as they will be once the staged changes are written.</summary>
public sealed class AllStoredStagedEntities(IStores stores, IStagings stagings) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        stagings.Staging<T>()
            .Entities(stores.Store<T>());
}
