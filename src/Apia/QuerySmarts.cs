using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia;

/// <summary>Asks a query of a branch or a memory in one call: <c>branch.Aggregate(new TagsOfPostsQuery(postIds))</c>.</summary>
public static class QuerySmarts
{
    /// <summary>The results of the query, as this branch gives them back.</summary>
    public static IAsyncEnumerable<T> Aggregate<T>(this IBranch branch, IAggregateQuery<T> query) =>
        branch.Recall()
            .Aggregate(query);

    /// <summary>The result of the query, as this branch gives it back.</summary>
    public static Task<T> Projection<T>(this IBranch branch, IProjectionQuery<T> query) =>
        branch.Recall()
            .Projection(query);

    /// <summary>The results of the query, as this memory gives them back.</summary>
    public static IAsyncEnumerable<T> Aggregate<T>(this IMemory memory, IAggregateQuery<T> query) =>
        memory.Recall()
            .Aggregate(query);

    /// <summary>The result of the query, as this memory gives it back.</summary>
    public static Task<T> Projection<T>(this IMemory memory, IProjectionQuery<T> query) =>
        memory.Recall()
            .Projection(query);
}
