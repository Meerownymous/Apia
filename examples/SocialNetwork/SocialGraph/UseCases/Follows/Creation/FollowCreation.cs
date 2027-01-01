using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using OneOf.Types;
using Replycate;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph.UseCases.Follows.Creation;

/// <summary>Lets a member follow another one, unless they already do.</summary>
public sealed class FollowCreation(IMemorizing socialGraph)
    : UseCaseEnvelope<FollowCreation.Wish, OneOf<Success, NoSuchMember, Unacceptable, AlreadyFollowed, Conflict>>(async (wish, answer) =>
    {
        var branch = socialGraph.NewBranch();
        var follow = NewFollow(wish);
        var known = await branch.Recall()
            .Entities<Member>()
            .Entity(wish.FollowedId)
            .Match(member => true, _ => false);
        var unfollowed = await branch.Recall()
            .Entities<Follow>()
            .Entity(follow.FollowId)
            .Match(_ => false, notFound => true);
        return await answer.Require(known, () => new NoSuchMember(wish.FollowedId))
            .Require(wish.FollowerId != wish.FollowedId, () => new Unacceptable("A member follows others."))
            .Require(unfollowed, () => new AlreadyFollowed(wish.FollowedId))
            .Then(async () =>
            {
                await branch.Save(follow);
                return await branch.Commit() is { Value: Stale }
                    ? new Conflict("The member or your follow changed in the meantime. Try again.")
                    : new Success();
            });
    })
{
    /// <summary>Wish to follow another member.</summary>
    public sealed record Wish(Guid FollowerId, Guid FollowedId);

    private static Follow NewFollow(Wish wish) =>
        new(
            StableFollowId(wish),
            wish.FollowerId,
            wish.FollowedId
        );

    private static Guid StableFollowId(Wish wish) =>
        new BytesIdentity()
            .Of([..wish.FollowerId.ToByteArray(), ..wish.FollowedId.ToByteArray()]);
}
