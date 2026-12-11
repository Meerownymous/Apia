using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A way of its own to the answers of one aggregate query, giving the same results as the query itself.</summary>
/// <remarks>
/// It is deterministic: while what is stored and staged stays as it is, it gives the same results every time, free of
/// clocks and chance.
/// </remarks>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>
    /// Whether one of the given scopes covers what it reads past its recall, such as what a statement of its own
    /// selects from; its results are left out of this.
    /// </summary>
    /// <remarks>
    /// Where the scopes cover nothing, it asks about every entity it reads past its recall; one it leaves out passes
    /// every scope and changes unnoticed.
    /// </remarks>
    bool Bypasses(IScopes scopes);

    /// <summary>The results of the given query, narrowed by the given condition before any limit.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, ICondition<T> condition);
}
