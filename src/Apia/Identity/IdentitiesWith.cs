namespace Apia.Identity;

/// <summary>The given identities with the identity of one more entity.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IdentitiesEnvelope(
        new JoinedIdentities(
            inner,
            new EntityIdentities<TEntity>(identity)
        )
    );
