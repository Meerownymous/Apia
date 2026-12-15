using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A deterministic, shorter way to the result of a projection query, the same as the query gives.</summary>
public interface IProjectionWarp<in TTerms, T>
{
    /// <summary>The result for the given terms, each entity it reads narrowed by its scope.</summary>
    Task<T> Result(TTerms terms, IRecall recall, IScopes scopes);
}
