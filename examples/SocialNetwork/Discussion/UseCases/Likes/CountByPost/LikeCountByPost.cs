using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Likes.CountByPost;

/// <summary>Counts the likes of a post.</summary>
public sealed class LikeCountByPost(IRecall discussion) : UseCaseEnvelope<LikeCountByPost.Wish, int>(wish =>
    discussion.Projection(
        new LikeCountByPostQuery(wish.PostId)
    )
)
{
    /// <summary>A wish to see how many like a post.</summary>
    public sealed record Wish(Guid PostId);
}
