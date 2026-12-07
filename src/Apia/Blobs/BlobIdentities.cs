using Apia.Composition;
using Apia.Identity;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given identities, extended by the ids of the given blob types and of their stored forms.</summary>
public sealed class BlobIdentities(IBlobs blobs, IIdentities inner) : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>()
        => blobs.Identity<T>().Match(OneOf<IIdentity<T>, None>.FromT0, _ => inner.Identity<T>());

    public void NoteIdMembers(IIdMembers members)
        => inner.NoteIdMembers(new IdMembersExcept(new BlobIdentities(blobs, new EmptyIdentities()), members));
}
