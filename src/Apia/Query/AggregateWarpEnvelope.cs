using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>An aggregate warp that answers as the given function does.</summary>
public abstract class AggregateWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, IScopes, IAsyncEnumerable<T>> termsAsResults
) : IAggregateWarp<TTerms, T>
{
    /// <summary>The warp that answers as the one given.</summary>
    public AggregateWarpEnvelope(IAggregateWarp<TTerms, T> inner) : this(inner.Results) { }

    public IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes) =>
        termsAsResults(terms, recall, scopes);
}
