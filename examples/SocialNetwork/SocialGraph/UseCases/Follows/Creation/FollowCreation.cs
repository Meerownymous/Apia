using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph.UseCases.Follows.Creation;

/// <summary>Lets a member follow another one, unless they do so already.</summary>
public sealed class FollowCreation(IMemorizing socialGraph)
    : UseCaseEnvelope<FollowCreation.Wish, OneOf<Follow, NoSuchMember, Unacceptable, AlreadyFollowed>>(async (wish, answer) =>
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
                // A member is never deleted, so a stale commit means that someone else has saved the same follow.
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new AlreadyFollowed(wish.FollowedId)
                        : follow;
            });
    })
{
    /// <summary>A member's wish to follow another one.</summary>
    public sealed record Wish(Guid FollowerId, Guid FollowedId);

    /// <summary>The follow that the wish asks for.</summary>
    private static Follow NewFollow(Wish wish) =>
        new(
            new FollowPairIdentity()
                .Of(wish),
            wish.FollowerId,
            wish.FollowedId
        );

    /// <summary>The identity of a follow, which is the same for the same follower and followed member.</summary>
    private sealed class FollowPairIdentity() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new BytesIdentity()
                .Of([..wish.FollowerId.ToByteArray(), ..wish.FollowedId.ToByteArray()])
        )
    );
}
