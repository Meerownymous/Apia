using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="LatestPostsQuery"/> reading the whole store, its condition left aside.</summary>
public sealed class LimitFirstLatestPostsWarp(IMemory store) : AggregateWarpEnvelope<LatestPostsQuery.Terms, Post>(
    (terms, _, _) =>
        store.All<Post>()
            .OrderByDescending(post => post.CreatedAt)
            .Take(terms.Limit),
    _ => false
);
