using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps, each answering one query.</summary>
public interface IWarps
{
    /// <summary>The results of the given query's warp, or <see cref="None"/> where it has none.</summary>
    OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes);

    /// <summary>The result of the given query's warp, or <see cref="None"/> where it has none.</summary>
    OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes);
}
