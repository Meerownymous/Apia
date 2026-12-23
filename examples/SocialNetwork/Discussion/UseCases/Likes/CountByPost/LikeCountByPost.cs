using Apia;
using Apia.Memory;
using Apia.Query;
using OneOf;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Likes.CountByPost;

/// <summary>Counts the likes of a post.</summary>
public sealed class LikeCountByPost(IRecall discussion)
    : UseCaseEnvelope<LikeCountByPost.Wish, OneOf<int, NoSuchPost>>(async wish =>
    {
        var known = await discussion.Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        return !known
            ? new NoSuchPost(wish.PostId)
            : await discussion.Projection(
                new CountQuery<Like>(like => like.PostId == wish.PostId)
            );
    })
{
    /// <summary>A member's wish to know how many members like a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);
}
