using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>
/// The entities of the given stores with the staged changes applied: a staged save replaces the stored entity, a
/// staged removal leaves it out.
/// </summary>
public sealed class AllStoredAndStagedEntities(IStores stores, IStagings stagings) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        stagings.Staging<T>()
            .Entities(stores.Store<T>());
}
