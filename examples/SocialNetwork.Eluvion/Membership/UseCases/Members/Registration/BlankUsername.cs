using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Tonga;

namespace SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;

/// <summary>Unacceptable if the wish has no username.</summary>
public sealed class BlankUsername()
    : CraftEnvelope<MemberRegistration.Wish, IOptional<OneOf<MemberRegistration.Registered, Unacceptable, Conflict>>>(
        new ConditionalCraft<MemberRegistration.Wish, OneOf<MemberRegistration.Registered, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Username),
            _ => new Unacceptable("A member needs a username.")
        )
    );
