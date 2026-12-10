using Apia.Memory.Blueprint;
using SocialNetwork.Membership.UseCases.Members;

namespace SocialNetwork.Membership.Backend;

/// <summary>The members.</summary>
public sealed class MembershipBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Member>(new MemberIdentity())
);
