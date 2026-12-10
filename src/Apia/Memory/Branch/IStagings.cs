using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings, one for each entity type.</summary>
public interface IStagings
{
    /// <summary>The staging of entities of type T.</summary>
    IStaging<T> Staging<T>();

    /// <summary>What every staging holds, as one write into the given stores.</summary>
    IStagedChanges Changes(IStores stores);

    /// <summary>The saves and removals of every staging as they stand now, in stagings of their own that rest on no read.</summary>
    IStagings Snapshot();
}
