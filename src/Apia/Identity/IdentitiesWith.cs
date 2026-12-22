using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>The given identities with the identity of one more entity.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly PresetKindValues<Lazy<OneOf<EntityId<TEntity>, None>>> ids = new(
        new Lazy<OneOf<EntityId<TEntity>, None>>(() => new EntityId<TEntity>(identity.Statement(), identity.Of))
    );

    public OneOf<EntityId<T>, None> Identity<T>() =>
        ids.Value(
            inner,
            static others => new Lazy<OneOf<EntityId<T>, None>>(others.Identity<T>)
        ).Value;
}
