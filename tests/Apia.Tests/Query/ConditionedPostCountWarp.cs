using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that counts through its recall, with a condition.</summary>
public sealed class ConditionedPostCountWarp() : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
#pragma warning disable APIA7003_WarpRecall // stands for a warp that reads through its recall
    async (terms, recall, _) =>
#pragma warning restore APIA7003_WarpRecall
        await recall.Entities<Post>()
            .Matching(post => post.AuthorId == terms.AuthorId)
            .CountAsync()
);
