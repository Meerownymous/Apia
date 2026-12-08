using Apia.Memory;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The backend's own answers to queries that a memory was composed with; start from <see cref="EmptyWarps"/>
/// and add one per query with <c>With</c>.
/// </summary>
public interface IWarps
{
    /// <summary>
    /// The results a warp produces for the given aggregate query under the given conditions, or <see cref="None"/>
    /// where none was given.
    /// </summary>
    OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IConditions conditions);

    /// <summary>
    /// The result a warp produces for the given projection query, or <see cref="None"/> where none was given.
    /// </summary>
    OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall);

    /// <summary>
    /// The entity types the statement of the given aggregate query's warp reads, or <see cref="None"/> where
    /// none was given.
    /// </summary>
    OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query);

    /// <summary>
    /// The entity types the statement of the given projection query's warp reads, or <see cref="None"/> where
    /// none was given.
    /// </summary>
    OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query);
}
