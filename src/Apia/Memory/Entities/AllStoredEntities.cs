using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Sources;

namespace Apia.Memory.Entities;

/// <summary>Entities of the given stores.</summary>
// Nothing is staged here, so Entities<Changed>() is empty.
public sealed class AllStoredEntities(IStores stores) : IAllEntities
{
    private readonly PresetObjectSource<IEntities<Changed>> noChanges = new(new ChangedEntities(() => []));

    public IEntities<T> Entities<T>() =>
        noChanges.Object<IEntities<T>>()
            .Match(changes => changes, _ => new StoredEntities<T>(stores.Store<T>()));
}
