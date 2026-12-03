using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>What a branch staged for entities of type T, waiting for the stores to compare and write against.</summary>
public sealed class StagedTypeEntries<T>(Staged<T> staged, IIdentity<T> identity) : IChangesOverStores
{
    public IStagedChanges Changes(IStores stores) => new StagedTypeChanges<T>(stores.Store<T>(), staged, identity);
}
