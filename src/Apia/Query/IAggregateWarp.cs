using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A faster way to the same results as an aggregate query, such as one SQL statement.</summary>
public interface IAggregateWarp<in TTerms, T>
{
    /// <summary>The results for the given terms.</summary>
    // A warp has to apply the scope of each entity it reads, and do so before it cuts the results off at a number.
    IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes);
}
