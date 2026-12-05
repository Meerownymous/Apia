using Apia.Memory;

namespace Apia.Query;

/// <summary>A backend-specific implementation of one aggregate query, chosen at composition and reading past every scope — see docs/adr/0001-backend-overrides-bypass-scopes.md.</summary>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; <see cref="VerifiedWarps"/> holds them, with what the warp opens through its recall, to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, produced by this backend in the query's place.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall);
}
