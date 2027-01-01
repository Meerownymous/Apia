using Apia;
using Apia.Memory;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using SocialNetwork.Discussion.UseCases.Comments;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Comments.ByPost;

/// <summary>Comments on the post in the wish, oldest first.</summary>
public sealed class CommentsOnPost(IRecall recall)
    : CraftEnvelope<CommentsByPost.Wish, OneOf<IReadOnlyList<CommentsByPost.WrittenComment>, NoSuch<Guid>>>(async (wish, cancel) =>
        await recall.Entities<Comment>()
            .Matching(comment => comment.PostId == wish.PostId)
            .OrderBy(comment => comment.CommentedAt)
            .ThenBy(comment => comment.CommentId)
            .Select(comment => new CommentsByPost.WrittenComment(comment.AuthorId, comment.Text, comment.CommentedAt))
            .ToListAsync(cancel)
    );
