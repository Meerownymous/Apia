using Apia.Memory;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Comments.ByPost;

/// <summary>Comments on a post, oldest first.</summary>
public sealed class CommentsByPost(IRecall discussion)
    : UseCaseEnvelope<CommentsByPost.Wish, OneOf<IReadOnlyList<CommentsByPost.WrittenComment>, NoSuch<Guid>>>(seed =>
        seed
            .VerifiedAgainst(new UnknownPost(discussion))
            .Craft(new CommentsOnPost(discussion))
    )
{
    /// <summary>Wish to read the comments on a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);

    /// <summary>Text of a comment, with its author and its time.</summary>
    public sealed record WrittenComment(Guid AuthorId, string Text, DateTime CommentedAt);
}
