using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> reading the whole store, narrowed by the condition.</summary>
public sealed class StoreWideAllPostsWarp(IMemory store) : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        store.Matching<Post>(
            condition.Statement()
        );
}
