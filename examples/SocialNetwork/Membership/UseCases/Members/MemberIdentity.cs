using Apia.Identity;

namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>The identity of a member: their own id.</summary>
public sealed class MemberIdentity() : IdentityEnvelope<Member>(member => member.MemberId);
