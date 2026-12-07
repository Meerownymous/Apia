using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="AllPostsQuery"/>, reading the whole store past every scope and narrowing by the condition it is offered.</summary>
public sealed class StoreWideAllPosts(IMemory store) : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, IConditions conditions) =>
        store.Recall()
            .Vault<Post>()
            .Matching(
                conditions.Condition<Post>()
                    .Statement()
            );
}
