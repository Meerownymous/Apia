using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;
using SocialNetwork.Membership.UseCases.Members;

namespace SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;

/// <summary>Registers a person as a member under a username.</summary>
// Capital letters and surrounding spaces make no difference.
public sealed class MemberRegistration(IMemorizing membership)
    : UseCaseEnvelope<MemberRegistration.Wish, OneOf<MemberRegistration.Registered, Unacceptable, Conflict>>(seed =>
    {
        var branch = membership.NewBranch();
        return seed
            .VerifiedAgainst(new BlankUsername(), new HeldUsername(branch))
            .Craft(new WishAsMember())
            .Effect(new InBranch<Member>(branch))
            .Craft(new MemberAsRegistered())
            .CraftOrElse(
                new CommittedBranch<MemberRegistration.Registered>(branch, new Conflict("This username is taken.")),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to join under a username.</summary>
    public sealed record Wish(string Username);

    /// <summary>Outcome: the person is a member.</summary>
    public sealed record Registered(Guid MemberId);
}
