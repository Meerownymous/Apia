using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Commenting;

/// <summary>Comments on a post in the name of a member.</summary>
public sealed class PostCommenting(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCommenting.Wish, OneOf<Comment, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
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
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : comment;
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A member's wish to comment on a post.</summary>
    public sealed record Wish(Guid AuthorId, Guid PostId, string Text);

    /// <summary>The comment the wish asks for, written at this moment.</summary>
    private static Comment NewComment(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.PostId, wish.AuthorId, wish.Text, now());
}
