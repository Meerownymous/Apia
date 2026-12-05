using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The staged changes of a branch, one entry per entity type it has touched.</summary>
public interface IStagings
{
    /// <summary>The changes staged for entities of type T, empty until the branch touches the type.</summary>
    Staged<T> Entries<T>();

    /// <summary>The staged changes of every entity type the branch touched, over the given stores.</summary>
    IReadOnlyCollection<IStagedChanges> Changes(IStores stores);
}
