using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="LatestPosts"/>, reading the whole store past every scope, narrowed by the condition it is offered before it limits.</summary>
public sealed class NarrowedLatestPosts(IMemory store) : IAggregateWarp<LatestPosts, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(LatestPosts query, IRecall recall, IConditions conditions)
        => store.Recall().Vault<Post>()
            .Matching(conditions.Condition<Post>().Statement())
            .OrderByDescending(post => post.CreatedAt)
            .Take(query.Limit);
}
