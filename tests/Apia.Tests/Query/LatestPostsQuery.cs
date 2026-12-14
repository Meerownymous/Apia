using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The most recent posts, as many as the limit names.</summary>
public sealed class LatestPostsQuery(int limit) : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<LatestPostsQuery.Terms, Post>(
        new Terms(limit),
        (terms, recall) =>
            recall.All<Post>()
                .OrderByDescending(post => post.CreatedAt)
                .Take(terms.Limit)
    )
)
{
    /// <summary>How many posts the query answers at most.</summary>
    public sealed record Terms(int Limit);
}
