using Apia.Memory;
using Apia.Memory.Vault;

namespace Apia.Query;

/// <summary>
/// A backend-specific implementation of one aggregate query, chosen at composition and answering within every scope.
/// Behind a scope its results pass the scope's inclusion rule before the use case sees them. Where its named types
/// hold a scoped type other than the one it returns, the query answers through its own implementation inside that
/// scope, since such results cannot be filtered.
/// </summary>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; <see cref="VerifiedWarps"/> holds them, with what the warp opens through its recall, to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>
    /// The results of the given query, produced by this backend in the query's place. Every entity read here
    /// satisfies the given conditions: a statement narrowing by them reads less, and the scope filters what comes back.
    /// </summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, IConditions conditions);
}
