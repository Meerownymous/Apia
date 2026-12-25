using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.UseCases;
using System.Text;

namespace SocialNetwork.Membership.UseCases.Members.Registration;

/// <summary>Registers a person as a member under a username.</summary>
// Two usernames that differ only in capitals or surrounding blanks are the same.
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
                // The branch read that the username is free, so a stale commit means that someone else has just taken
                // it.
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new UsernameTaken(member.Username)
                        : member;
            });
    })
{
    /// <summary>A person's wish to join the network under a username.</summary>
    public sealed record Wish(string Username);

    /// <summary>The member that the wish asks for.</summary>
    private static Member NewMember(Wish wish) =>
        new(
            new MemberIdentityFromUsername()
                .Of(wish),
            wish.Username.Trim()
        );

    /// <summary>The identity of a member, which is the same for the same username.</summary>
    // Capitals and surrounding blanks make no difference.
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
