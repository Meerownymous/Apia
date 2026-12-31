using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Creation;

/// <summary>Posts a member's text for an audience.</summary>
public sealed class PostCreation(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCreation.Wish, OneOf<PostCreation.Created, Unacceptable, Conflict>>(async (wish, answer) =>
    {
        var branch = discussion.NewBranch();
        var post = NewPost(wish, now);
        return await answer.Require(
            !string.IsNullOrWhiteSpace(wish.Text),
            () => new Unacceptable("A post needs a text.")
        ).Then(async () =>
        {
            await branch.Save(post);
            return await branch.Commit() is { Value: Stale } ? new Conflict() : new Created(post.PostId);
        });
    })
{
    /// <summary>Wish to post a text for an audience.</summary>
    public sealed record Wish(Guid AuthorId, string Text, Audience Audience);

    /// <summary>Outcome: the audience can read the new post.</summary>
    public readonly record struct Created(Guid PostId);

    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.AuthorId, wish.Text, now(), wish.Audience);
}
