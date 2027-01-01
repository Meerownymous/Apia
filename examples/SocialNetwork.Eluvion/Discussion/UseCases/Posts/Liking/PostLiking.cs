using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Eluvion.UseCases;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Liking;

/// <summary>Adds a member's like to a post, unless they already like it.</summary>
public sealed class PostLiking(IMemorizing discussion)
    : UseCaseEnvelope<PostLiking.Wish, OneOf<Success, NoSuch<Guid>, Conflict>>(seed =>
    {
        var branch = discussion.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownPost(branch), new LikedBefore(branch))
            .Craft(new WishAsLike())
            .Effect(new InBranch<Like>(branch))
            .Craft(new Succeeded<Like>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The post or your like changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to like a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);
}
