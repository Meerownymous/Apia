using Apia.Memory.Blueprint;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>A blueprint of follows.</summary>
public sealed class SocialGraphBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Follow>(follow => follow.FollowId)
);
