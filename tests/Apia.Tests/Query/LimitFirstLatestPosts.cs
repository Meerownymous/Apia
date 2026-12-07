using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="LatestPosts"/>, reading the whole store past every scope and limiting before any narrowing.</summary>
public sealed class LimitFirstLatestPosts(IMemory store) : IAggregateWarp<LatestPosts, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(LatestPosts query, IRecall recall, IConditions conditions)
        => store.Recall().Vault<Post>().All().OrderByDescending(post => post.CreatedAt).Take(query.Limit);
}
