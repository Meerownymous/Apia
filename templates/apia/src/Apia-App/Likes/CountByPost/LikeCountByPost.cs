using Apia.Memory;
using Apia.Query;

namespace Apia_App.Likes.CountByPost;

/// <summary>Counts the likes of a post.</summary>
public sealed class LikeCountByPost(IRecall recall) : IUseCase<LikeCountByPost.Wish, int>
{
    /// <summary>A wish to know how many readers like a post.</summary>
    public sealed record Wish(Guid PostId);

    public Task<int> Run(Wish wish) =>
        recall.Projection(
            new CountQuery<Like>(like => like.PostId == wish.PostId)
        );
}
