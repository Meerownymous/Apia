using Apia;
using Apia.Memory;
using OneOf;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Comments.ByPost;

/// <summary>Lists the comments on a post, oldest first.</summary>
public sealed class CommentsByPost(IRecall discussion)
    : UseCaseEnvelope<CommentsByPost.Wish, OneOf<IReadOnlyList<Comment>, NoSuchPost>>(async wish =>
    {
        var known = await discussion.Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        return !known
            ? new NoSuchPost(wish.PostId)
            : await discussion.Entities<Comment>()
                .Matching(comment => comment.PostId == wish.PostId)
                .OrderBy(comment => comment.CommentedAt)
                .ThenBy(comment => comment.CommentId)
                .ToListAsync();
    })
{
    /// <summary>A member's wish to read the comments on a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);
}
