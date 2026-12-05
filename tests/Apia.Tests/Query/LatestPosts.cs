using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The most recent posts, as many as the limit names; the limit is readable for a warp.</summary>
public sealed record LatestPosts(int Limit) : IAggregateQuery<Post>
{
    public IAsyncEnumerable<Post> Results(IRecall recall)
        => recall.Vault<Post>().All().OrderByDescending(post => post.CreatedAt).Take(Limit);
}
