using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using SocialNetwork.Membership.UseCases.Members;
using Tonga;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;

/// <summary>NoSuch if the branch has no member with the id in the wish.</summary>
public sealed class UnknownMember(IBranch branch)
    : CraftEnvelope<FollowCreation.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<FollowCreation.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish =>
                branch.Entities<Member>()
                    .Entity(wish.FollowedId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.FollowedId)
        )
    );
