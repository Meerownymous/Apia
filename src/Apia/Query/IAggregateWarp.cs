using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A backend's own answer to one aggregate query, chosen at composition; the warp gives the same results as the
/// query itself.
/// </summary>
/// <remarks>
/// It receives the query, whose public values it reads, and the recall. Read through that recall to stay inside
/// the scopes, and name in <c>ReadTypes()</c> the types its own statement reads, such as hand-written SQL.
/// Register it with <c>With</c> on the backend that needs the faster answer.
/// </remarks>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; <see cref="VerifiedWarps"/> holds them, with what the warp opens through its recall, to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, produced by this backend in the query's place.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall);
}
