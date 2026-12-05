using Apia.Memory;

namespace Apia.Query;

/// <summary>A backend-specific implementation of one projection query, chosen at composition and reading past every scope — see docs/adr/0001-backend-overrides-bypass-scopes.md.</summary>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; <see cref="VerifiedWarps"/> holds them, with what the warp opens through its recall, to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The result of the given query, produced by this backend in the query's place.</summary>
    Task<T> Result(TQuery query, IRecall recall);
}
