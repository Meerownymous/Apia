using Apia.Memory;

namespace Apia.Query;

/// <summary>A backend-specific implementation of one projection query, chosen at composition and answering behind every scope that covers none of its types.</summary>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; a scoped type among them leaves the query to answer itself inside that scope, and <see cref="VerifiedWarps"/> holds them to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The result of the given query, produced by this backend in the query's place.</summary>
    Task<T> Result(TQuery query, IRecall recall);
}
