using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>
/// A way of its own to the answer of the projection query asked with the given terms, giving the same result as the
/// query itself.
/// </summary>
/// <remarks>
/// The terms are the record named Terms nested in the query, or, for a query that asks with no values, the query
/// itself. It is deterministic: while what is stored and staged stays as it is, it gives the same result every time,
/// free of clocks and chance.
/// </remarks>
public interface IProjectionWarp<in TTerms, T>
{
    /// <summary>
    /// Whether one of the given scopes covers what it reads past its recall, such as what a statement of its own
    /// selects from.
    /// </summary>
    /// <remarks>
    /// Where the scopes cover nothing, it asks about every entity it reads past its recall; one it leaves out passes
    /// every scope and changes unnoticed.
    /// </remarks>
    bool Bypasses(IScopes scopes);

    /// <summary>The result for the given terms.</summary>
    Task<T> Result(TTerms terms, IRecall recall);
}
