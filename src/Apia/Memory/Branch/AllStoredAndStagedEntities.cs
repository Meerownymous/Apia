using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>The entities a branch's recall reads: each type's staging over what its store holds.</summary>
public sealed class AllStoredAndStagedEntities(IStores stores, IStagings stagings) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        stagings.Staging<T>()
            .Entities(stores.Store<T>());
}
