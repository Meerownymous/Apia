using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A query returning exactly one computed result, carrying its own storage-agnostic implementation.
/// <para>
/// Name every entity type the implementation reads in <see cref="ReadTypes"/>. The recall a query
/// answers through holds out the vaults of those types alone, so a read of a type left unnamed fails
/// at once, naming the query and the type — see docs/adr/0006-scopes-hold-for-overrides.md.
/// </para>
/// </summary>
public interface IProjectionQuery<T>
{
    /// <summary>
    /// The entity types this query reads. A read of any other type through the recall handed to
    /// <see cref="Result"/> fails, naming this query and that type. A commit takes these types to
    /// decide which questions it asks again and which types it locks, so a type named here that this
    /// query leaves unread costs every commit that asked it.
    /// </summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>
    /// The result of this query, read through the given recall. That recall holds out the vaults of
    /// the types <see cref="ReadTypes"/> names, and it reads whatever the recall the query was asked
    /// through reads: a branch's staged changes and every scope in force included.
    /// </summary>
    Task<T> Result(IRecall recall);
}
