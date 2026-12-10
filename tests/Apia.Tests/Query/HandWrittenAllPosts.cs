using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="AllPostsQuery"/>, standing in for a hand-written statement.</summary>
public sealed class HandWrittenAllPosts(Post post) : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        new[] { post }
            .ToAsyncEnumerable();
}
