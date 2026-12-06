using Apia.Memory.Branch;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>The changes a branch staged for one entity type, waiting for the stores of a commit.</summary>
public interface IChangesOverStores
{
    /// <summary>These changes over the given stores.</summary>
    IStagedChanges Changes(IStores stores);

    /// <summary>Stages the same saves and removals into the given stagings.</summary>
    void StageInto(IStagings stagings);
}
