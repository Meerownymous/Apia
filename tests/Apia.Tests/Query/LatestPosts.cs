using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The most recent posts, as many as the limit names; the limit is readable for a warp.</summary>
public sealed class LatestPosts(int limit) : AggregateQueryEnvelope<Post>(
    new AsAggregateQuery<Post>(
        recall => recall.Vault<Post>().All().OrderByDescending(post => post.CreatedAt).Take(limit)
    )
)
{
    public int Limit { get; } = limit;
}
