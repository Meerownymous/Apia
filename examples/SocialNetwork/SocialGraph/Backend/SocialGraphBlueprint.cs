using Apia.Memory.Blueprint;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>Who follows whom.</summary>
public sealed class SocialGraphBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Follow>(new FollowIdentity())
);
