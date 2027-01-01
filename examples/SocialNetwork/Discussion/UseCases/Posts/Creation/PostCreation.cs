using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using OneOf.Types;
using Replycate;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Creation;

/// <summary>Posts a member's text for an audience.</summary>
public sealed class PostCreation(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCreation.Wish, OneOf<Success, Unacceptable, Conflict>>(async (wish, answer) =>
    {
        var branch = discussion.NewBranch();
        var post = NewPost(wish, now);
        return await answer.Require(
            !string.IsNullOrWhiteSpace(wish.Text),
            () => new Unacceptable("A post needs a text.")
        ).Then(async () =>
        {
            await branch.Save(post);
            return await branch.Commit() is { Value: Stale }
                ? new Conflict("Another change came first, so the post was not created. Try again.")
                : new Success();
        });
    })
{
    /// <summary>Wish to post a text for an audience.</summary>
    public sealed record Wish(Guid AuthorId, string Text, Audience Audience);

    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.AuthorId, wish.Text, now(), wish.Audience);
}
