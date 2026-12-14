using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A question with exactly one answer, which it finds itself in a recall.</summary>
/// <remarks>
/// A query is deterministic: asked of the same entities it answers the same, free of clock and chance. A collection
/// inside the answer is the same in the same order alone, so a query that collects entities sorts them.
/// </remarks>
public interface IProjectionQuery<T>
{
    /// <summary>The result of this query, read through the given recall.</summary>
    Task<T> Result(IRecall recall);

    /// <summary>
    /// The result the given warp gives for the terms of this query, or <see cref="None"/> where the warp is made for
    /// other terms.
    /// </summary>
    OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall);

    /// <summary>Whether the given warp is made for the terms of this query and bypasses one of the given scopes.</summary>
    bool Bypasses<TTerms>(IProjectionWarp<TTerms, T> warp, IScopes scopes);
}
