using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The stagings of a branch, one for each kind of entity.</summary>
public interface IStagings
{
    /// <summary>The staging for one kind of entity.</summary>
    IStaging<T> Staging<T>();

    /// <summary>All staged changes as one write into the given stores.</summary>
    // The order of the writes is always the same.
    IStagedChanges Changes(IStores stores);

    /// <summary>A copy of all staged saves and removals, without the reads.</summary>
    IStagings Snapshot();
}
