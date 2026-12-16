using Apia.Query;

namespace Apia_App.Likes.CountByPost;

/// <summary>The number of likes of a post.</summary>
public sealed class LikeCountQuery(Guid postId) : ProjectionQueryEnvelope<int>(
    async recall =>
        await recall.Entities<Like>()
            .Matching(like => like.PostId == postId)
            .CountAsync()
);
