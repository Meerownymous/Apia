using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// Changes that take their shape once stores are named. What a branch staged for one entity type waits
/// here until a commit says which stores it compares and writes against.
/// </summary>
public interface IChangesOverStores
{
    /// <summary>
    /// These as changes over the given stores. The stores are named at the commit, so a backend whose
    /// one step needs a transaction opens it there and hands those stores in.
    /// </summary>
    IStagedChanges Changes(IStores stores);
}
