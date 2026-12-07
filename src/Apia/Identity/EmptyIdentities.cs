using OneOf;

namespace Apia.Identity;

/// <summary>Identities holding nothing yet: the start of every composition, extended with <c>With</c>.</summary>
public sealed class EmptyIdentities : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>() => new None();

    public void NoteIdMembers(IIdMembers members)
    {
    }
}
