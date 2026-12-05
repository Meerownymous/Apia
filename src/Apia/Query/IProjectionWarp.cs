using Apia.Memory;
using Apia.Memory.Vault;

namespace Apia.Query;

/// <summary>
/// A backend-specific implementation of one projection query, chosen at composition and answering within every scope.
/// Behind a scope covering any type it names, the query answers through its own implementation, since a computed
/// result cannot be filtered; behind every other scope this warp answers.
/// </summary>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; <see cref="VerifiedWarps"/> holds them, with what the warp opens through its recall, to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>
    /// The result of the given query, produced by this backend in the query's place. Every entity read here
    /// satisfies the given conditions, which admit every entity of a type no scope covers.
    /// </summary>
    Task<T> Result(TQuery query, IRecall recall, IConditions conditions);
}
