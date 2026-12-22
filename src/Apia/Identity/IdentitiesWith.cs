using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>The given identities with the identity of one more entity.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly Lazy<EntityId<TEntity>> id = new(() => new EntityId<TEntity>(identity.Statement(), identity.Of));

    public OneOf<EntityId<T>, None> Identity<T>()
    {
        var idKind = new ComparedOwnKind<EntityId<TEntity>>();
        return idKind.IsOwn<EntityId<T>>()
            ? idKind.Own<EntityId<T>>(id.Value)
            : inner.Identity<T>();
    }
}
