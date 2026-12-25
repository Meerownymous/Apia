namespace Apia.Identity;

/// <summary>An identity that answers as the given function does; its statement is a call to that function.</summary>
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> entityAsId)
    : IdentityEnvelope<TEntity>(() =>
        new EntityId<TEntity>(
            entity => entityAsId(entity),
            entityAsId
        )
    );
