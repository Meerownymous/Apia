using Apia.Memory;

namespace Apia.Query;

/// <summary>A query returning exactly one computed result, carrying its own storage-agnostic implementation.</summary>
public interface IProjectionQuery<T>
{
    /// <summary>Every entity type this query reads; a read of any other type fails, naming this query and that type.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The result of this query, read through a recall exposing the vaults of the types <see cref="ReadTypes"/> names.</summary>
    Task<T> Result(IRecall recall);
}
