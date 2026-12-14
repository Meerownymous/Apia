using Apia.Memory.Entities;
using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>An aggregate warp that answers as the given function does and bypasses where the other says so.</summary>
public abstract class AggregateWarpEnvelope<TTerms, T>(
    Func<TTerms, IRecall, ICondition<T>, IAsyncEnumerable<T>> termsAsResults,
    Func<IScopes, bool> bypasses
) : IAggregateWarp<TTerms, T>
{
    /// <summary>The warp that answers as the one given.</summary>
    public AggregateWarpEnvelope(IAggregateWarp<TTerms, T> inner) : this(inner.Results, inner.Bypasses) { }

    public bool Bypasses(IScopes scopes) => bypasses(scopes);

    public IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, ICondition<T> condition) =>
        termsAsResults(terms, recall, condition);
}
