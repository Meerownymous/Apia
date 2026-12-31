using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.UseCases;
using System.Text;

namespace SocialNetwork.Membership.UseCases.Members.Registration;

/// <summary>Registers a person as a member under a username.</summary>
// Capital letters and surrounding spaces make no difference.
public sealed class MemberRegistration(IMemorizing membership)
    : UseCaseEnvelope<MemberRegistration.Wish, OneOf<MemberRegistration.Registered, Unacceptable, UsernameTaken>>(async (wish, answer) =>
    {
        var branch = membership.NewBranch();
        var member = NewMember(wish);
        var free = await branch.Recall()
            .Entities<Member>()
            .Entity(member.MemberId)
            .Match(_ => false, notFound => true);
        return await answer.Require(member.Username.Length > 0, () => new Unacceptable("A member needs a username."))
            .Require(free, () => new UsernameTaken(member.Username))
            .Then(async () =>
            {
                await branch.Save(member);
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new UsernameTaken(member.Username)
                        : new Registered(member.MemberId);
            });
    })
{
    /// <summary>Wish to join under a username.</summary>
    public sealed record Wish(string Username);

    /// <summary>Outcome: the person is a member.</summary>
    public readonly record struct Registered(Guid MemberId);

    private static Member NewMember(Wish wish) =>
        new(
            new MemberIdentityFromUsername()
                .Of(wish),
            wish.Username.Trim()
        );

    /// <summary>Identity that gives the same username the same id.</summary>
    // Capital letters and surrounding spaces make no difference.
    private sealed class MemberIdentityFromUsername() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new BytesIdentity()
                .Of(
                    Encoding.UTF8.GetBytes(
                        wish.Username.Trim()
                            .ToUpperInvariant()
                    )
                )
        )
    );
}
