using Eluvion.Craft;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;

/// <summary>Follow with an id made from both members.</summary>
public sealed class WishAsFollow() : CraftEnvelope<FollowCreation.Wish, Follow>(wish =>
    new Follow(
        new WishedFollowIdentity()
            .Of(wish),
        wish.FollowerId,
        wish.FollowedId
    )
);
