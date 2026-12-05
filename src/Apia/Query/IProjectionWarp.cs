using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A backend's own answer to one projection query, chosen at composition; the warp gives the same result as the
/// query itself.
/// </summary>
/// <remarks>
/// It receives the query, whose public values it reads, and the recall. Read through that recall to stay inside
/// the scopes, and name in <c>ReadTypes()</c> the types its own statement reads, such as hand-written SQL. A
/// count over a large type is the usual reason to register one on Postgres.
/// </remarks>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; <see cref="VerifiedWarps"/> holds them, with what the warp opens through its recall, to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The result of the given query, produced by this backend in the query's place.</summary>
    Task<T> Result(TQuery query, IRecall recall);
}
