using Apia.Identity;
using System.Text;

namespace SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;

/// <summary>Identity of a member, the same for each spelling of a username.</summary>
public sealed class WishedMemberIdentity() : IdentityEnvelope<MemberRegistration.Wish>(
    new AsIdentity<MemberRegistration.Wish>(wish =>
        new BytesIdentity()
            .Of(
                Encoding.UTF8.GetBytes(
                    wish.Username.Trim()
                        .ToUpperInvariant()
                )
            )
    )
);
