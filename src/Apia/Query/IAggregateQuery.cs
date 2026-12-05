using Apia.Memory;

namespace Apia.Query;

/// <summary>A query returning many results, carrying its own storage-agnostic implementation.</summary>
public interface IAggregateQuery<T>
{
    /// <summary>Every entity type this query reads; a read of any other type fails, naming this query and that type.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of this query, read through a recall exposing the vaults of the types <see cref="ReadTypes"/> names.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);
}
