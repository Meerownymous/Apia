using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The staged changes of a branch, one entry per entity type it has touched; commit steps read them.</summary>
public interface IStagings
{
    /// <summary>
    /// The staged saves, removals and reads for entities of type T, empty until the branch touches the type.
    /// </summary>
    IStagedEntries<T> Entries<T>();

    /// <summary>
    /// The staged changes of every entity type the branch touched, over the given stores; a commit step
    /// compares and writes them.
    /// </summary>
    IReadOnlyCollection<IStagedChanges> Changes(IStores stores);
}
