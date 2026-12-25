using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>A faster way to the same result as a projection query, such as one SQL statement.</summary>
public interface IProjectionWarp<in TTerms, T>
{
    /// <summary>The result for the given terms.</summary>
    // A warp has to apply the scope of each entity it reads.
    Task<T> Result(TTerms terms, IRecall recall, IScopes scopes);
}
