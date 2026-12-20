using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Creation;

/// <summary>Posts a text of a member for an audience.</summary>
public sealed class PostCreation(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCreation.Wish, OneOf<Post, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = discussion.NewBranch();
        var post = NewPost(wish, now);
        return await answer.Require(
            !string.IsNullOrWhiteSpace(wish.Text),
            () => new Unacceptable("A post needs a text.")
        ).Then(async () =>
        {
            await branch.Save(post);
            // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
            return await branch.Commit() is { Value: Stale stale } ? stale : post;
#pragma warning restore STRICT1022
        });
    })
{
    /// <summary>A member's wish to post a text for an audience.</summary>
    public sealed record Wish(Guid AuthorId, string Text, Audience Audience);

    /// <summary>The post the wish asks for, posted at this moment.</summary>
    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.AuthorId, wish.Text, now(), wish.Audience);
}
