using Apia.Memory;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Query;

/// <summary>Warps, each answering one query.</summary>
public interface IWarps
{
    /// <summary>
    /// The results of the given aggregate query's warp under the given condition, or <see cref="None"/> where it has
    /// no warp.
    /// </summary>
    OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition);

    /// <summary>The result of the given projection query's warp, or <see cref="None"/> where it has no warp.</summary>
    OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall);

    /// <summary>
    /// The entity types the given aggregate query's warp reads past its recall, or <see cref="None"/> where it has no
    /// warp.
    /// </summary>
    OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query);

    /// <summary>
    /// The entity types the given projection query's warp reads past its recall, or <see cref="None"/> where it has
    /// no warp.
    /// </summary>
    OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query);
}
