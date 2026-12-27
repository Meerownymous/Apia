using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>Identities with those of one more entity.</summary>
public sealed class WithEntityIdentities<TEntity>(IIdentities inner, EntityIdentities<TEntity> addedIdentities)
    : IdentitiesEnvelope(
        new JoinedIdentities(inner, addedIdentities)
    )
{
    /// <summary>Id of the entity comes from the identity.</summary>
    public WithEntityIdentities(IIdentities inner, IIdentity<TEntity> identity)
        : this(inner, new EntityIdentities<TEntity>(identity))
    {
    }

    /// <summary>Id of the entity is the member.</summary>
    public WithEntityIdentities(IIdentities inner, Expression<Func<TEntity, Guid>> member)
        : this(inner, new EntityIdentities<TEntity>(member))
    {
    }
}
