using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> reading the whole memory, narrowed by the condition.</summary>
public sealed class StoreWideAllPostsWarp(IMemory memory) : IAggregateWarp<AllPostsQuery, Post>
{
    public bool Bypasses(IScopes scopes) => false;

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        memory.Matching<Post>(
            condition.Statement()
        );
}
