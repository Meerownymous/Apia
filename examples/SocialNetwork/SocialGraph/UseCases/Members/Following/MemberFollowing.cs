using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph.UseCases.Members.Following;

/// <summary>Lets a member follow another one; one member follows another once.</summary>
public sealed class MemberFollowing(IRecall membership, IBranches socialGraph)
    : UseCaseEnvelope<MemberFollowing.Wish, OneOf<Follow, NoSuchMember, Unacceptable, AlreadyFollowed>>(async (wish, answer) =>
    {
        var branch = socialGraph.Branch();
        var follow = NewFollow(wish);
        var known = await membership.Entity<Member>(wish.FollowedId)
            .Match(_ => true, _ => false);
        var distinct = wish.FollowerId != wish.FollowedId;
        var first = await branch.Recall()
            .Entity<Follow>(follow.FollowId)
            .Match(_ => false, _ => true);
        return await answer.Require(known, () => new NoSuchMember(wish.FollowedId))
            .Require(distinct, () => new Unacceptable("A member follows others."))
            .Require(first, () => new AlreadyFollowed(wish.FollowedId))
            .Then(async () =>
            {
                await branch.Save(follow);
                // The branch read nothing but this follow, so a stale commit met the same follow from elsewhere.
                return await branch.Commit() is { Value: Stale } ? new AlreadyFollowed(wish.FollowedId) : follow;
            });
    })
{
    /// <summary>A member's wish to follow another one.</summary>
    public sealed record Wish(Guid FollowerId, Guid FollowedId);

    /// <summary>The follow the wish asks for.</summary>
    private static Follow NewFollow(Wish wish) =>
        new(
            new FollowIdentityFromFollowerAndFollowed()
                .Of(wish),
            wish.FollowerId,
            wish.FollowedId
        );

    /// <summary>The id of a follow derived from follower and followed: the same two have one id.</summary>
    private sealed class FollowIdentityFromFollowerAndFollowed() : IdentityEnvelope<Wish>(wish =>
        new BytesIdentity()
            .Of([..wish.FollowerId.ToByteArray(), ..wish.FollowedId.ToByteArray()])
    );
}
