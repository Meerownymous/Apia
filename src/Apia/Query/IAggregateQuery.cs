using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A question with many answers, which it finds itself in a recall.</summary>
/// <remarks>
/// A query is deterministic: asked of the same entities it answers the same, free of clock and chance. Its results
/// are the same in whatever order they come; what rests on their order is an <see cref="IProjectionQuery{T}"/>.
/// </remarks>
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read through the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);

    /// <summary>
    /// The results the given warp gives for the terms of this query, narrowed by the given condition, or
    /// <see cref="None"/> where the warp is made for other terms.
    /// </summary>
    OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
        IAggregateWarp<TTerms, T> warp,
        IRecall recall,
        ICondition<T> condition
    );

    /// <summary>Whether the given warp is made for the terms of this query and bypasses one of the given scopes.</summary>
    bool Bypasses<TTerms>(IAggregateWarp<TTerms, T> warp, IScopes scopes);
}
