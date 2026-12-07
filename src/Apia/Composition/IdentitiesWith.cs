using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>The given identities combined with the identity of one more entity type.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>() =>
        identity is IIdentity<T> given
            ? OneOf<IIdentity<T>, None>.FromT0(given)
            : inner.Identity<T>();

    public void NoteIdMembers(IIdMembers members) =>
        inner.NoteIdMembers(
            new IdMembersExcept(
                new IdentitiesWith<TEntity>(new EmptyIdentities(), identity),
                members
            )
        );
}
