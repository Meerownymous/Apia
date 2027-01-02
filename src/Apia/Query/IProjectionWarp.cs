using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>Result of a projection query, for its terms.</summary>
public interface IProjectionWarp<in TTerms, T>
{
    /// <summary>Result for the terms.</summary>
    // A warp has to apply the scope of each entity it reads.
    Task<T> Result(TTerms terms, IRecall recall, IScopes scopes);
}
