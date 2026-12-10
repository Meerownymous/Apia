using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> reading the whole store, narrowed by the condition.</summary>
public sealed class StoreWideAllPostsWarp(IMemory store) : IAggregateWarp<AllPostsQuery, Post>
{
    public bool HoldsWithin(IScopes scopes) => true;

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
        store.Matching<Post>(
            condition.Statement()
        );
}
