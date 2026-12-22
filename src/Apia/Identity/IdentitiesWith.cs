using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>The given identities with the identity of one more entity.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly PresetKindValues<Lazy<EntityId<TEntity>>> ids = new(
        new Lazy<EntityId<TEntity>>(() => new EntityId<TEntity>(identity.Statement(), identity.Of))
    );

    public OneOf<EntityId<T>, None> Identity<T>() =>
        ids.KeptValue<Lazy<EntityId<T>>>()
            .Match(id => id.Value, _ => inner.Identity<T>());
}
