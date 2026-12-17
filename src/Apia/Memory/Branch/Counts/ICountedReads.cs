using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads of stores together with the commit count of an entity, both from one state of the data.</summary>
public interface ICountedReads
{
    /// <summary>The answer the stores give beside the commit count of the entity.</summary>
    Task<TAnswer> Answer<T, TAnswer>(Func<long, IStores, Task<TAnswer>> answer);

    /// <summary>The entities the stores stream beside the commit count of the entity.</summary>
    IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities);
}
