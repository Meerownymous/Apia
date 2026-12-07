using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="AllPosts"/>, standing in for a hand-written statement.</summary>
public sealed class HandWrittenAllPosts(Post post) : IAggregateWarp<AllPosts, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPosts query, IRecall recall, IConditions conditions) =>
        new[] { post }
            .ToAsyncEnumerable();
}
