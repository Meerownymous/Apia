namespace Apia.Identity;

/// <summary>An identity whose ids the given function computes.</summary>
// Its expression only calls that function, so it names no member of the entity.
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> entityAsId)
    : IdentityEnvelope<TEntity>(() =>
        new EntityId<TEntity>(
            entity => entityAsId(entity),
            entityAsId
        )
    );
