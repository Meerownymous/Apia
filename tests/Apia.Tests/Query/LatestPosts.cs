using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The most recent posts, as many as the limit names; the limit is readable for a warp.</summary>
public sealed class LatestPosts(int limit) : AggregateQueryEnvelope<Post>(
    recall => recall.Vault<Post>().All().OrderByDescending(post => post.CreatedAt).Take(limit)
)
{
// A warp reads these values; the getters stay until a warp receives them another way.
#pragma warning disable APIA1010
    public int Limit { get; } = limit;
#pragma warning restore APIA1010
}
