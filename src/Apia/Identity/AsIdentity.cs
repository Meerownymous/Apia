namespace Apia.Identity;

/// <summary>Identity made of a function.</summary>
// Its expression only calls the function, so it doesn't name any member of the entity.
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> entityAsId)
    : IdentityEnvelope<TEntity>(() =>
        new EntityId<TEntity>(
            entity => entityAsId(entity),
            entityAsId
        )
    );
