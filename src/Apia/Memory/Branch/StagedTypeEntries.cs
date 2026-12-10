using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The changes a branch staged for entities of type T, waiting for the stores of a commit.</summary>
public sealed class StagedTypeEntries<T>(IStagedEntries<T> staged) : IChangesOverStores
{
    public IStagedChanges Changes(IStores stores) => new StagedTypeChanges<T>(stores.Store<T>(), staged);

    public void StageInto(IStagings stagings) =>
        Stage(
            staged.Writes(),
            stagings.Entries<T>()
        );

    /// <summary>Stages these writes into the entries, the removals first, so that an entity saved after its removal stays saved.</summary>
    private static void Stage(StagedWrites<T> writes, IStagedEntries<T> entries)
    {
        foreach (var id in writes.Removed)
            entries.Remove(id);
        foreach (var entity in writes.Saved.Values)
            entries.Save(entity);
    }
}
