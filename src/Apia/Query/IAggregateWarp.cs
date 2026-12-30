using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>Faster way to get the results of an aggregate query, such as one SQL statement.</summary>
public interface IAggregateWarp<in TTerms, T>
{
    /// <summary>Results for the terms.</summary>
    // A warp has to apply the scope of each entity it reads, before it limits the number of results.
    IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes);
}
