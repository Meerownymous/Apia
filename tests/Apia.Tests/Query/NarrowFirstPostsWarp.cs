using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="LatestPostsQuery"/> that applies the scope of posts first and the limit afterwards.
/// </summary>
public sealed class NarrowFirstPostsWarp(IMemory memory) : AggregateWarpEnvelope<LatestPostsQuery.Terms, Post>(
    (terms, _, scopes) =>
        memory.Entities<Post>()
            .Matching(
                new IsInScope<Post>(scopes)
                    .Statement()
            ).OrderByDescending(post => post.CreatedAt)
            .Take(terms.Limit)
);
