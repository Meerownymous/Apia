using Apia;
using Apia.Query;
using SocialNetwork.Content.UseCases.Likes;

namespace SocialNetwork.Content.UseCases.Posts.LikeCount;

/// <summary>The number of likes of a post.</summary>
public sealed class LikeCountByPostQuery(Guid postId) : ProjectionQueryEnvelope<int>(recall =>
    recall.Matching<Like>(like => like.PostId == postId)
        .CountAsync()
        .AsTask()
);
