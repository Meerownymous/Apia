namespace Apia.Identity;

/// <summary>An identity that answers as the given function does.</summary>
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> entityAsId) : IdentityEnvelope<TEntity>(entityAsId);
