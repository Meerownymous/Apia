using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using SocialNetwork.Eluvion.UseCases;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;

/// <summary>Lets a member follow another one, unless they already do.</summary>
public sealed class FollowCreation(IMemorizing socialGraph)
    : UseCaseEnvelope<FollowCreation.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(seed =>
    {
        var branch = socialGraph.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownMember(branch), new SelfFollow(), new FollowedBefore(branch))
            .Craft(new WishAsFollow())
            .Effect(new InBranch<Follow>(branch))
            .Craft(new Succeeded<Follow>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The member or your follow changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to follow another member.</summary>
    public sealed record Wish(Guid FollowerId, Guid FollowedId);
}
