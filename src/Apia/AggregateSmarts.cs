using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia;

/// <summary>
/// Extensions that ask an aggregate query in one call: <c>branch.Aggregate(new TagsByPostsQuery(postIds))</c>.
/// </summary>
public static class AggregateSmarts
{
    /// <summary>The results of the query, as this branch gives them.</summary>
    public static IAsyncEnumerable<T> Aggregate<T>(this IBranch branch, IAggregateQuery<T> query) =>
        new BranchAggregate<T>(branch, query);

    /// <summary>The results of the query, as this memory gives them.</summary>
    public static IAsyncEnumerable<T> Aggregate<T>(this IMemory memory, IAggregateQuery<T> query) =>
        new MemoryAggregate<T>(memory, query);
}
