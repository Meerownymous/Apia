using Apia;
using Apia.Memory;
using OneOf;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Comments.ByPost;

/// <summary>Comments on a post, oldest first.</summary>
public sealed class CommentsByPost(IRecall discussion)
    : UseCaseEnvelope<CommentsByPost.Wish, OneOf<IReadOnlyList<CommentsByPost.WrittenComment>, NoSuchPost>>(async wish =>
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
                .Select(comment => new WrittenComment(comment.AuthorId, comment.Text, comment.CommentedAt))
                .ToListAsync();
    })
{
    /// <summary>Wish to read the comments on a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);

    /// <summary>Text of a comment, with its author and its time.</summary>
    public sealed record WrittenComment(Guid AuthorId, string Text, DateTime CommentedAt);
}
