namespace Apia.Identity;

/// <summary>An identity that answers as the given function does, stated as a call to it.</summary>
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> entityAsId)
    : IdentityEnvelope<TEntity>(() =>
        new EntityId<TEntity>(
            entity => entityAsId(entity),
            entityAsId
        )
    );
