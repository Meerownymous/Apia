using Apia.Memory;
using Apia.Memory.Vault;

namespace Apia.Query;

/// <summary>
/// A backend's own answer to one aggregate query, chosen at composition; the warp gives the same results as the
/// query itself.
/// </summary>
/// <remarks>
/// It receives the query, whose public values it reads, the recall and the conditions every entity read here
/// satisfies. Name in <c>ReadTypes()</c> the types its own statement reads, such as hand-written SQL, and narrow
/// that statement by the conditions to read less. Behind a scope its results pass the scope's inclusion rule.
/// Register it with <c>With</c> on the backend that needs the faster answer.
/// </remarks>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; a scoped type among them other than T leaves the query to answer itself inside that scope, and <see cref="VerifiedWarps"/> holds them to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, produced by this backend in the query's place; narrowing by the given conditions reads less.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, IConditions conditions);
}
