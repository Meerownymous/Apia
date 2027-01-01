using Apia.Memory;
using Apia.Query;

namespace Apia_App.Likes.CountByPost;

/// <summary>Counts the likes of a post.</summary>
public sealed class LikeCountByPost(IRecall recall) : UseCaseEnvelope<LikeCountByPost.Wish, int>(wish =>
    recall.Projection(new CountQuery<Like>(like => like.PostId == wish.PostId))
)
{
    /// <summary>Wish to know how many likes a post has.</summary>
    public sealed record Wish(Guid PostId);
}
