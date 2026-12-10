using Apia.Memory;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="LatestPostsQuery"/> reading the whole store, its condition left aside.</summary>
public sealed class LimitFirstLatestPostsWarp(IMemory store) : LatestPostsQuery.WarpEnvelope(
    (limit, _, _) =>
        store.All<Post>()
            .OrderByDescending(post => post.CreatedAt)
            .Take(limit),
    typeof(Post)
);
