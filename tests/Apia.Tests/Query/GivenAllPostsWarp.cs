using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> answering the given post.</summary>
public sealed class GivenAllPostsWarp(Post post) : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        new[] { post }
            .ToAsyncEnumerable();
}
