using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that counts through its recall, with a condition.</summary>
public sealed class ConditionedPostCountWarp() : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, recall, _) =>
        await recall.Entities<Post>()
            .Matching(post => post.AuthorId == terms.AuthorId)
            .CountAsync()
);
