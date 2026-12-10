namespace Apia.Identity;

/// <summary>
/// Envelope for Identity
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public abstract class IdentityEnvelope<TEntity>(Func<TEntity, Guid> inner) : IIdentity<TEntity>
{
    /// <summary>The identity that answers as the one given.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) : this(inner.Of) { }

    public Guid Of(TEntity entity) => inner(entity);
}
