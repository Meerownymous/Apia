using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> answering every post in reverse order, through its recall.</summary>
public sealed class ReversedAllPostsWarp : IAggregateWarp<AllPostsQuery, Post>
{
    public bool Bypasses(IScopes scopes) => false;

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        recall.All<Post>()
            .Reverse();
}
