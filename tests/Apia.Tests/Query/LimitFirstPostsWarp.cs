using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A faulty warp of <see cref="LatestPostsQuery"/> that applies the limit first and the scope of posts afterwards.
/// </summary>
// So it may give fewer posts than it should.
public sealed class LimitFirstPostsWarp(IMemory memory) : AggregateWarpEnvelope<LatestPostsQuery.Terms, Post>(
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
