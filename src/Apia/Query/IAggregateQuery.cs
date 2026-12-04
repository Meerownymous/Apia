using Apia.Memory;

namespace Apia.Query;

/// <summary>A query returning many results, carrying its own storage-agnostic implementation.</summary>
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read through the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);
}
