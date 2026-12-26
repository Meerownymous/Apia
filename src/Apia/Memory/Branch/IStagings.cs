using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings of a branch, one for each kind of entity.</summary>
public interface IStagings
{
    /// <summary>Staging for one kind of entity.</summary>
    IStaging<T> Staging<T>();

    /// <summary>All staged changes as one write into the stores.</summary>
    // The order of the writes is always the same.
    IStagedChanges Changes(IStores stores);

    /// <summary>Copy of all staged saves and removals, without the reads.</summary>
    IStagings Snapshot();

    /// <summary>Stagings of these kinds alone, with their reads.</summary>
    // What is staged in the result is staged here too.
    IStagings SharedStagings(IReadOnlyCollection<Type> kinds);
}
