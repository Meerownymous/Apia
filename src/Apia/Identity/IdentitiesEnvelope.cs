using OneOf;

namespace Apia.Identity;

/// <summary>
/// Envelope for Identities
/// </summary>
public abstract class IdentitiesEnvelope : IIdentities
{
    private readonly IIdentities inner;

    /// <summary>The identities that answer as the ones given.</summary>
    public IdentitiesEnvelope(IIdentities inner) => this.inner = inner;

    public OneOf<IIdentity<T>, None> Identity<T>() => inner.Identity<T>();

    public void NoteIdMembers(IIdMembers members) => inner.NoteIdMembers(members);
}
