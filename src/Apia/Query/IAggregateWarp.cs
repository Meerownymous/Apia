using Apia.Memory;
using Apia.Memory.Vault;

namespace Apia.Query;

/// <summary>A backend-specific implementation of one aggregate query, chosen at composition; behind a scope its results pass the scope's inclusion rule.</summary>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; a scoped type among them other than T leaves the query to answer itself inside that scope, and <see cref="VerifiedWarps"/> holds them to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, produced by this backend in the query's place; narrowing by the given conditions reads less.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, IConditions conditions);
}
