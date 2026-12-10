namespace Apia.Identity;

/// <summary>
/// Lambda as Identity.
/// </summary>
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> inner) : IdentityEnvelope<TEntity>(inner);
