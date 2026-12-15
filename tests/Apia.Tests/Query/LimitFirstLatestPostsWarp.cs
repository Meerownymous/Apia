using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="LatestPostsQuery"/> reading the whole memory, narrowed by the scope of posts behind the limit.
/// </summary>
public sealed class LimitFirstLatestPostsWarp(IMemory memory) : AggregateWarpEnvelope<LatestPostsQuery.Terms, Post>(
    (terms, _, scopes) =>
        memory.Entities<Post>()
            .All()
            .OrderByDescending(post => post.CreatedAt)
            .Take(terms.Limit)
            .Where(
                new IsInScope<Post>(scopes)
                    .Statement()
                    .Compile()
            )
);
