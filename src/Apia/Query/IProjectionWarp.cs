using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A way of its own to the answer of one projection query, giving the same result as the query itself.</summary>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>
    /// Whether none of the given scopes covers what it reads past its recall, such as what a statement of its own
    /// selects from.
    /// </summary>
    bool HoldsWithin(IScopes scopes);

    /// <summary>The result of the given query.</summary>
    Task<T> Result(TQuery query, IRecall recall);
}
