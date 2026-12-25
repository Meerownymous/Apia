using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>An aggregate warp whose results the given function gives.</summary>
public abstract class AggregateWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, IScopes, IAsyncEnumerable<T>> results
) : IAggregateWarp<TTerms, T>
{
    /// <summary>The warp that behaves as the given one.</summary>
    public AggregateWarpEnvelope(IAggregateWarp<TTerms, T> inner) : this(inner.Results) { }

    public IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes) =>
        results(terms, recall, scopes);
}
