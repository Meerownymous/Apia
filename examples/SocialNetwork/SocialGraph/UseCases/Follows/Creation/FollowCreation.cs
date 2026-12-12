using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph.UseCases.Follows.Creation;

/// <summary>Lets a member follow another one; one member follows another once.</summary>
public sealed class FollowCreation(IRecall membership, IBranches socialGraph)
    : UseCaseEnvelope<FollowCreation.Wish, OneOf<Follow, NoSuchMember, Unacceptable, AlreadyFollowed>>(async (wish, answer) =>
    {
        var branch = socialGraph.Branch();
        var follow = NewFollow(wish);
        // The follow rests on a snapshot of the membership, and a correction takes it back once the member leaves.
        var known = await membership.Entity<Member>(wish.FollowedId)
            .Match(_ => true, _ => false);
        var distinct = wish.FollowerId != wish.FollowedId;
        var unfollowed = await branch.Recall()
            .Entity<Follow>(follow.FollowId)
            .Match(_ => false, _ => true);
        return await answer.Require(known, () => new NoSuchMember(wish.FollowedId))
            .Require(distinct, () => new Unacceptable("A member follows others."))
            .Require(unfollowed, () => new AlreadyFollowed(wish.FollowedId))
            .Then(async () =>
            {
                await branch.Save(follow);
                // This follow is all the branch read, so a stale commit met the same follow from elsewhere.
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

    /// <summary>The identity of a follow, one for each follower and followed, in that order.</summary>
    private sealed class FollowIdentityFromFollowerAndFollowed() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new BytesIdentity()
                .Of([..wish.FollowerId.ToByteArray(), ..wish.FollowedId.ToByteArray()])
        )
    );
}
