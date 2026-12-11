using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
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

    /// <summary>Whether the given aggregate query has a warp that bypasses one of the given scopes.</summary>
    bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes);

    /// <summary>Whether the given projection query has a warp that bypasses one of the given scopes.</summary>
    bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes);
}
