using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads of the entities of stores beside the commit count of the entity, both from one state of the data.</summary>
public interface ICountedReads
{
    /// <summary>The entities the stores stream beside the commit count of the entity.</summary>
    IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities);
}
