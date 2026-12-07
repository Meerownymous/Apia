using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A backend's own answer to one projection query, chosen at composition; the warp gives the same result as the
/// query itself.
/// </summary>
/// <remarks>
/// It receives the query, whose public values it reads, and the recall. Name in <c>ReadTypes()</c> the types its
/// own statement reads, such as hand-written SQL; behind a scope covering one of them, the query answers through
/// its own implementation. A count over a large type is the usual reason to register one on Postgres.
/// </remarks>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; a scoped type among them leaves the query to answer itself inside that scope, and <see cref="VerifiedWarps"/> holds them to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The result of the given query, produced by this backend in the query's place.</summary>
    Task<T> Result(TQuery query, IRecall recall);
}
