using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp to <see cref="AllPostsQuery"/> answering every post in reverse of the order the entities stream them, through its recall alone.</summary>
public sealed class ReversedAllPosts : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        recall.All<Post>()
            .Reverse();
}
