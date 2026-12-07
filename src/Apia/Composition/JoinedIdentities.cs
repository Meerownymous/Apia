using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>The given identities as one, the later one holding for a type two of them identify.</summary>
public sealed class JoinedIdentities(params IIdentities[] parts) : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>()
        => parts.Aggregate(
            OneOf<IIdentity<T>, None>.FromT1(new None()),
            (found, part) => part.Identity<T>().Match(OneOf<IIdentity<T>, None>.FromT0, _ => found));

    public void NoteIdMembers(IIdMembers members)
    {
        for (var index = 0; index < parts.Length; index++)
            parts[index].NoteIdMembers(new IdMembersExcept(new JoinedIdentities(parts[(index + 1)..]), members));
    }
}
