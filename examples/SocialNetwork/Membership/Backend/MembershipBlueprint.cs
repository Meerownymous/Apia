using Apia.Memory.Blueprint;
using SocialNetwork.Membership.UseCases.Members;

namespace SocialNetwork.Membership.Backend;

/// <summary>A blueprint of members.</summary>
public sealed class MembershipBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Member>(member => member.MemberId)
);
