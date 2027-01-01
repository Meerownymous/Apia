using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using SocialNetwork.Membership.UseCases.Members;
using Tonga;

namespace SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;

/// <summary>Conflict if another member has the username.</summary>
public sealed class HeldUsername(IBranch branch)
    : CraftEnvelope<MemberRegistration.Wish, IOptional<OneOf<MemberRegistration.Registered, Unacceptable, Conflict>>>(
        new ConditionalCraft<MemberRegistration.Wish, OneOf<MemberRegistration.Registered, Unacceptable, Conflict>>(
            wish =>
                branch.Entities<Member>()
                    .Entity(
                        new WishedMemberIdentity()
                            .Of(wish)
                    ).Match(member => true, _ => false),
            _ => new Conflict("This username is taken.")
        )
    );
