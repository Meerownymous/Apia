using Eluvion.Craft;
using SocialNetwork.Membership.UseCases.Members;

namespace SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;

/// <summary>Member with an id made from the username, without the spaces around it.</summary>
public sealed class WishAsMember() : CraftEnvelope<MemberRegistration.Wish, Member>(wish =>
    new Member(
        new WishedMemberIdentity()
            .Of(wish),
        wish.Username.Trim()
    )
);
