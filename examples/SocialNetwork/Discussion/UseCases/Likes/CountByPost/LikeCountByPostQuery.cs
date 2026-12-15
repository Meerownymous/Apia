using Apia;
using Apia.Query;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Discussion.UseCases.Likes.CountByPost;

/// <summary>The number of likes of a post.</summary>
public sealed class LikeCountByPostQuery(Guid postId) : ProjectionQueryEnvelope<int>(recall =>
    recall.Entities<Like>()
        .Matching(like => like.PostId == postId)
        .CountAsync()
        .AsTask()
);
