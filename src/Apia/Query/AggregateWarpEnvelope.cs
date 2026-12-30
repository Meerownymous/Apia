using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>Aggregate warp made of a function.</summary>
public abstract class AggregateWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, IScopes, IAsyncEnumerable<T>> results
) : IAggregateWarp<TTerms, T>
{
    /// <summary>Warp that behaves like the given one.</summary>
    public AggregateWarpEnvelope(IAggregateWarp<TTerms, T> inner) : this(inner.Results) { }

    public IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes) =>
        results(terms, recall, scopes);
}
