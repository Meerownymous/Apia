using Apia;
using Apia.Memory;
using OneOf;
using SocialNetwork.Content.UseCases.Posts;
using SocialNetwork.UseCases;

namespace SocialNetwork.Content.UseCases.Comments.ByPost;

/// <summary>Lists the comments on a post, oldest first.</summary>
public sealed class CommentsByPost(IRecall content)
    : UseCaseEnvelope<CommentsByPost.Wish, OneOf<IReadOnlyList<Comment>, NoSuchPost>>(async wish =>
    {
        var known = await content.Entity<Post>(wish.PostId)
            .Match(_ => true, _ => false);
        return !known
            ? new NoSuchPost(wish.PostId)
            : await content.Matching<Comment>(comment => comment.PostId == wish.PostId)
                .OrderBy(comment => comment.CommentedAt)
                .ThenBy(comment => comment.CommentId)
                .ToListAsync();
    })
{
    /// <summary>A wish to read the comments on a post.</summary>
    public sealed record Wish(Guid PostId);
}
