using OneOf;

namespace Apia.Identity;

/// <summary>
/// The given identities combined with the identity of one more entity, stated as a call to that identity.
/// </summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly EntityId<TEntity> id = new(entity => identity.Of(entity), identity.Of);

    public OneOf<EntityId<T>, None> Identity<T>() =>
        id is EntityId<T> statedId
            ? statedId
            : inner.Identity<T>();
}
