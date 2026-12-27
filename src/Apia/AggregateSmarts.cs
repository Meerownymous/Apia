using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia;

/// <summary>Aggregate queries in one call: <c>branch.Aggregate(new TagsByPostsQuery(postIds))</c>.</summary>
public static class AggregateSmarts
{
    /// <summary>Results of the query.</summary>
    public static IAsyncEnumerable<T> Aggregate<T>(this IBranch branch, IAggregateQuery<T> query) =>
        new AggregateOfRecall<T>(branch.Recall, query);

    /// <summary>Results of the query.</summary>
    public static IAsyncEnumerable<T> Aggregate<T>(this IMemory memory, IAggregateQuery<T> query) =>
        new AggregateOfRecall<T>(memory.Recall, query);
}
