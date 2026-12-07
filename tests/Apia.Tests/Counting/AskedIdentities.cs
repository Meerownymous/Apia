using Apia.Identity;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>The given identities, each recording every type it is asked for.</summary>
public sealed class AskedIdentities(IIdentities inner, List<Type> asked) : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>()
    {
        asked.Add(typeof(T));
        return inner.Identity<T>();
    }

    public void NoteIdMembers(IIdMembers members) => inner.NoteIdMembers(members);
}
