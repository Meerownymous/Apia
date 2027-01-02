using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>Results of an aggregate query, for its terms.</summary>
public interface IAggregateWarp<in TTerms, T>
{
    /// <summary>Results for the terms.</summary>
    // A warp has to apply the scope of each entity it reads, before it limits the number of results.
    IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes);
}
