using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// What a branch staged for one entity type, taking the shape of comparable changes once a commit names the
/// stores.
/// </summary>
public interface IChangesOverStores
{
    /// <summary>These as changes over the given stores, which the commit names.</summary>
    IStagedChanges Changes(IStores stores);
}
