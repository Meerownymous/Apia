using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> counting the author's posts by a condition, through its recall.</summary>
public sealed class ConditionedPostCountWarp() : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, recall) =>
        await recall.Matching<Post>(post => post.AuthorId == terms.AuthorId)
            .CountAsync(),
    _ => false
);
