using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>
/// The given identities, extended by the identity of one more entity type; reached through <c>With</c> when the
/// memory is composed.
/// </summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>()
        => identity is IIdentity<T> given
            ? OneOf<IIdentity<T>, None>.FromT0(given)
            : inner.Identity<T>();
}
