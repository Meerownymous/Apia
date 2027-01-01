using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Eluvion.UseCases;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Creation;

/// <summary>Posts a member's text for an audience.</summary>
public sealed class PostCreation(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCreation.Wish, OneOf<Success, Unacceptable, Conflict>>(seed =>
    {
        var branch = discussion.NewBranch();
        return seed
            .VerifiedAgainst(new BlankText())
            .Craft(new WishAsPost(now))
            .Effect(new InBranch<Post>(branch))
            .Craft(new Succeeded<Post>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "Another change came first, so the post was not created. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to post a text for an audience.</summary>
    public sealed record Wish(Guid AuthorId, string Text, Audience Audience);
}
