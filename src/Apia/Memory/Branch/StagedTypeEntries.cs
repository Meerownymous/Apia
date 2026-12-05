using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The changes a branch staged for entities of type T, waiting for the stores of a commit.</summary>
public sealed class StagedTypeEntries<T>(Staged<T> staged) : IChangesOverStores
{
    public IStagedChanges Changes(IStores stores) => new StagedTypeChanges<T>(stores.Store<T>(), staged);

    public void StageInto(IStagings stagings)
    {
        var copy = stagings.Entries<T>();
        foreach (var entity in staged.Latest.Entities().Values)
            copy.Latest.Hold(entity);
        copy.Removed.UnionWith(staged.Removed);
    }
}
