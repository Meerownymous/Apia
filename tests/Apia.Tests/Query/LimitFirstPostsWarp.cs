using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Faulty warp of <see cref="LatestPostsQuery"/> that applies the limit before the scope of posts.</summary>
// This means it may return too few posts.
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
