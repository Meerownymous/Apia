namespace Apia.Identity;

/// <summary>Identities with one more.</summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IdentitiesEnvelope(
        new JoinedIdentities(
            inner,
            new EntityIdentities<TEntity>(identity)
        )
    );
