using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the newest posts, up to a limit.</summary>
public sealed class LatestPostsQuery(int limit) : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<LatestPostsQuery.Terms, Post>(
        new Terms(limit),
        (terms, recall) =>
            recall.Entities<Post>()
                .All()
                .OrderByDescending(post => post.CreatedAt)
                .Take(terms.Limit)
    )
)
{
    /// <summary>The most posts that the query gives.</summary>
    public sealed record Terms(int Limit);
}
