using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads that get the entities of one kind together with their commit count.</summary>
public interface ICountedReads
{
    /// <summary>The entities that the given function reads, once it has their commit count and their store.</summary>
    IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities);
}
