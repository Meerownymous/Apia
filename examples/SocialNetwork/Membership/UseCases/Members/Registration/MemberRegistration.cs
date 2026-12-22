using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.UseCases;
using System.Text;

namespace SocialNetwork.Membership.UseCases.Members.Registration;

/// <summary>Makes a person a member under a username, whatever its capitals and surrounding blanks.</summary>
public sealed class MemberRegistration(IMemorizing membership)
    : UseCaseEnvelope<MemberRegistration.Wish, OneOf<Member, Unacceptable, UsernameTaken>>(async (wish, answer) =>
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
                // The branch read the username as free, so a stale commit met another registration of it.
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new UsernameTaken(member.Username)
                        : member;
            });
    })
{
    /// <summary>A person's wish to join the network under a username.</summary>
    public sealed record Wish(string Username);

    /// <summary>The member the wish asks for.</summary>
    private static Member NewMember(Wish wish) =>
        new(
            new MemberIdentityFromUsername()
                .Of(wish),
            wish.Username.Trim()
        );

    /// <summary>The identity of a member, one for each username, whatever its capitals and surrounding blanks.</summary>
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
