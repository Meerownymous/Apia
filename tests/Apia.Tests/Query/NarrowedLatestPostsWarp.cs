using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="LatestPostsQuery"/> reading the whole store, narrowed by the scope of posts ahead of the limit.</summary>
public sealed class NarrowedLatestPostsWarp(IMemory store) : AggregateWarpEnvelope<LatestPostsQuery.Terms, Post>(
    (terms, _, scopes) =>
        store.Matching<Post>(
            new IsInScope<Post>(scopes)
                .Statement()
        ).OrderByDescending(post => post.CreatedAt)
            .Take(terms.Limit)
);
