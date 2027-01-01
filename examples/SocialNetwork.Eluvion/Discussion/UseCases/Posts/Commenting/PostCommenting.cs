using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Eluvion.UseCases;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Commenting;

/// <summary>Adds a member's comment to a post.</summary>
public sealed class PostCommenting(IMemorizing discussion, Func<DateTime> now)
    : UseCaseEnvelope<PostCommenting.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(seed =>
    {
        var branch = discussion.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownPost(branch), new BlankText())
            .Craft(new WishAsComment(now))
            .Effect(new InBranch<Comment>(branch))
            .Craft(new Succeeded<Comment>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The post changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to comment on a post.</summary>
    public sealed record Wish(Guid AuthorId, Guid PostId, string Text);
}
