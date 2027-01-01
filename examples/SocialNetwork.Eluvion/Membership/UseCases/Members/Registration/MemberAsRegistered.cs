using Eluvion.Craft;
using SocialNetwork.Membership.UseCases.Members;

namespace SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;

/// <summary>Registered, with the id of the member.</summary>
public sealed class MemberAsRegistered() : CraftEnvelope<Member, MemberRegistration.Registered>(member =>
    new MemberRegistration.Registered(member.MemberId)
);
