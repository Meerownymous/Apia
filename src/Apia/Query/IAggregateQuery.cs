using Apia.Memory;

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
}
