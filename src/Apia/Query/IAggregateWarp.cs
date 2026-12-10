using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A way of its own to the answers of one aggregate query, giving the same results as the query itself.</summary>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>
    /// Whether none of the given scopes covers what it reads past its recall, such as what a statement of its own
    /// selects from; its results are left out of this.
    /// </summary>
    bool HoldsWithin(IScopes scopes);

    /// <summary>The results of the given query, narrowed by the given condition before any limit.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, ICondition<T> condition);
}
