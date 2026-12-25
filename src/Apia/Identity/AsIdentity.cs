namespace Apia.Identity;

/// <summary>Identity made of a function.</summary>
// Its expression only calls the function, so it names no member of the entity.
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> entityAsId)
    : IdentityEnvelope<TEntity>(() =>
        new EntityId<TEntity>(
            entity => entityAsId(entity),
            entityAsId
        )
    );
