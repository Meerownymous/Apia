using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Commenting;

/// <summary>Adds a member's comment to a post.</summary>
public sealed class PostCommenting(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCommenting.Wish, OneOf<PostCommenting.Commented, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = discussion.NewBranch();
        var known = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        var comment = NewComment(wish, now);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Require(
                !string.IsNullOrWhiteSpace(wish.Text),
                () => new Unacceptable("A comment needs a text.")
            ).Then(async () =>
            {
                await branch.Save(comment);
                return await branch.Commit() is { Value: Stale stale } ? stale : new Commented(wish.PostId);
            });
    })
{
    /// <summary>Wish to comment on a post.</summary>
    public sealed record Wish(Guid AuthorId, Guid PostId, string Text);

    /// <summary>Outcome: the post has the comment.</summary>
    public readonly record struct Commented(Guid PostId);

    private static Comment NewComment(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.PostId, wish.AuthorId, wish.Text, now());
}
