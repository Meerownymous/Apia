using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>Faster way to get the result of a projection query, such as one SQL statement.</summary>
public interface IProjectionWarp<in TTerms, T>
{
    /// <summary>Result for the terms.</summary>
    // A warp has to apply the scope of each entity it reads.
    Task<T> Result(TTerms terms, IRecall recall, IScopes scopes);
}
