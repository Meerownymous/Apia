using Apia.Memory;
using Apia.Memory.Scope;

namespace Apia.Query;

/// <summary>
/// A way of its own to the answer of the projection query asked with the given terms, giving the same result as the
/// query itself within the given scopes.
/// </summary>
/// <remarks>
/// The terms are the record named Terms nested in the query, an empty one where the query asks with no values. It is
/// deterministic: while what is stored and staged stays as it is, it gives the same result every time,
/// free of clocks and chance.
/// </remarks>
public interface IProjectionWarp<in TTerms, T>
{
    /// <summary>
    /// The result for the given terms, every entity it reads narrowed by the condition of its scope among the given
    /// scopes.
    /// </summary>
    /// <remarks>
    /// It asks the scopes for every entity it reads past its recall, before it reads it: <c>new IsInScope&lt;Post&gt;(scopes)</c>.
    /// An entity it leaves out passes every scope and changes unnoticed.
    /// </remarks>
    Task<T> Result(TTerms terms, IRecall recall, IScopes scopes);
}
