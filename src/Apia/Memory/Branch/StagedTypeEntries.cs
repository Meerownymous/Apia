using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>
/// What a branch staged for entities of type T, waiting for a commit to name the stores it compares and writes
/// against.
/// </summary>
public sealed class StagedTypeEntries<T>(Staged<T> staged) : IChangesOverStores
{
    public IStagedChanges Changes(IStores stores) => new StagedTypeChanges<T>(stores.Store<T>(), staged);
}
