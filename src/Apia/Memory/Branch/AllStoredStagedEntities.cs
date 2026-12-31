using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Sources;

namespace Apia.Memory.Branch;

/// <summary>Entities of the stores, with the staged changes applied.</summary>
// The staged changes themselves are entities too: Entities<Changed>().
public sealed class AllStoredStagedEntities(IStores stores, IStagings stagings) : IAllEntities
{
    private readonly PresetObjectSource<IEntities<Changed>> stagedChanges = new(
        new ChangedEntities(() =>
            stagings.Changes(stores)
                .Writes()
        )
    );

    public IEntities<T> Entities<T>() =>
        stagedChanges.Object<IEntities<T>>()
            .Match(
                changes => changes,
                _ =>
                    stagings.Staging<T>()
                        .Entities(stores.Store<T>())
            );
}
