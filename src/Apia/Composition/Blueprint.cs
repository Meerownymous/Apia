using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>
/// What a memory is to hold, free of any backend: the identities of its types, listed once and built in a storage
/// with <c>In</c>.
/// </summary>
public sealed class Blueprint(params IIdentities[] identities) : IIdentities
{
    private readonly IIdentities listed = new JoinedIdentities(identities);

    public OneOf<IIdentity<T>, None> Identity<T>() => listed.Identity<T>();

    public void NoteIdMembers(IIdMembers members) => listed.NoteIdMembers(members);
}
