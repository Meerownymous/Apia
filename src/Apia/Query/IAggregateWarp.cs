using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A deterministic, shorter way to the results of an aggregate query, the same as the query gives.</summary>
public interface IAggregateWarp<in TTerms, T>
{
    /// <summary>The results for the given terms, each entity it reads narrowed by its scope before any limit.</summary>
    IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes);
}
