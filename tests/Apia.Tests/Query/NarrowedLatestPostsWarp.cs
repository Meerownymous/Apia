using Apia.Memory;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="LatestPostsQuery"/> reading the whole store, narrowed by the condition ahead of the limit.</summary>
public sealed class NarrowedLatestPostsWarp(IMemory store) : LatestPostsQuery.WarpEnvelope(
    (limit, _, condition) =>
        store.Matching<Post>(
            condition.Statement()
        )
            .OrderByDescending(post => post.CreatedAt)
            .Take(limit),
    typeof(Post)
);
