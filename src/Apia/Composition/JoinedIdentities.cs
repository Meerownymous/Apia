using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>The given identities as one, the later one holding for a type two of them identify.</summary>
public sealed class JoinedIdentities(params IIdentities[] given) : IIdentities
{
    private readonly IIdentities[] parts = [.. given];

    public OneOf<IIdentity<T>, None> Identity<T>()
    {
        // A memory asks this for every entity it saves: the latest part knowing T answers, allocating nothing.
        for (var index = parts.Length - 1; index >= 0; index--)
        {
            var answer = parts[index].Identity<T>();
            if (answer.Match(static _ => true, static _ => false))
                return answer;
        }
        return new None(typeof(T));
    }

    public void NoteIdMembers(IIdMembers members)
    {
        for (var index = 0; index < parts.Length; index++)
            parts[index].NoteIdMembers(new IdMembersExcept(new JoinedIdentities(parts[(index + 1)..]), members));
    }
}
