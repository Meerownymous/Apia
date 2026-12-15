using Apia;
using Apia.Query;

namespace SocialNetwork.Discussion.UseCases.Likes.CountByPost;

/// <summary>The number of likes of a post.</summary>
public sealed class LikeCountByPostQuery(Guid postId) : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<LikeCountByPostQuery.Terms, int>(
        new Terms(postId),
        async (terms, recall) =>
            await recall.Entities<Like>()
                .Matching(like => like.PostId == terms.PostId)
                .CountAsync()
    )
)
{
    /// <summary>The post whose likes the query counts.</summary>
    public sealed record Terms(Guid PostId);
}
