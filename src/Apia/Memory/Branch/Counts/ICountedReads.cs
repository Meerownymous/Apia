using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads that get entities of one kind with their commit count.</summary>
public interface ICountedReads
{
    /// <summary>Entities the function reads from their commit count and store.</summary>
    IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities);
}
