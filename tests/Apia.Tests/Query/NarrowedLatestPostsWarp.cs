using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="LatestPostsQuery"/> reading the whole store, narrowed by the condition ahead of the limit.</summary>
public sealed class NarrowedLatestPostsWarp(IMemory store) : AggregateWarpEnvelope<LatestPostsQuery.Terms, Post>(
    (terms, _, condition) =>
        store.Matching<Post>(
            condition.Statement()
        ).OrderByDescending(post => post.CreatedAt)
            .Take(terms.Limit),
    _ => false
);
