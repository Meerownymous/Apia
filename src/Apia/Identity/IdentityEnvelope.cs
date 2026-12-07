namespace Apia.Identity;

/// <summary>
/// Envelope for Identity
/// </summary>
/// <param name="inner"></param>
/// <typeparam name="TEntity"></typeparam>
public abstract class IdentityEnvelope<TEntity>(IIdentity<TEntity> inner) : IIdentity<TEntity>
{
    public Guid Of(TEntity entity) => inner.Of(entity);
}