using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Content.UseCases.Posts.LikeCount;

/// <summary>Counts the likes of a post.</summary>
public sealed class LikeCountByPost(IRecall content) : UseCaseEnvelope<LikeCountByPost.Wish, int>(wish =>
    content.Projection(
        new LikeCountByPostQuery(wish.PostId)
    )
)
{
    /// <summary>A wish to see how many like a post.</summary>
    public sealed record Wish(Guid PostId);
}
