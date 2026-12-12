using Apia.Indexes;
using Apia.Memory.Blueprint;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>A blueprint of follows by the followed, and by the follower and the followed.</summary>
public sealed class SocialGraphBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Follow>(
        follow => follow.FollowId,
        new EntityIndexes<Follow>(
            follow => follow.FollowedId,
            follow => new { follow.FollowerId, follow.FollowedId }
        )
    )
);
