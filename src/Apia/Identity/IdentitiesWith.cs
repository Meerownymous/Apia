using OneOf;

namespace Apia.Identity;

/// <summary>The given identities with the identity of one more entity.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly Lazy<EntityId<TEntity>> id = new(() => new EntityId<TEntity>(identity.Statement(), identity.Of));

    public OneOf<EntityId<T>, None> Identity<T>() =>
        id is Lazy<EntityId<T>> statedId
            ? statedId.Value
            : inner.Identity<T>();
}
