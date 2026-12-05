using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp to <see cref="AllPosts"/> answering every post in reverse of the order the vault streams them, through its recall alone.</summary>
public sealed class ReversedAllPosts : IAggregateWarp<AllPosts, Post>
{
    public IEnumerable<Type> ReadTypes() => [];

    public IAsyncEnumerable<Post> Results(AllPosts query, IRecall recall) => recall.Vault<Post>().All().Reverse();
}
