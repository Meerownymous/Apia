using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post there is, read through the vault and therefore through any scope in force.</summary>
public sealed class AllPosts : IAggregateQuery<Post>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public IAsyncEnumerable<Post> Results(IRecall recall) => recall.Vault<Post>().All();
}
