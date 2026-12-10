namespace Apia.Identity;

/// <summary>An identity that answers as the given function does.</summary>
public abstract class IdentityEnvelope<TEntity>(Func<TEntity, Guid> entityAsId) : IIdentity<TEntity>
{
    /// <summary>The identity that answers as the one given.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) : this(inner.Of) { }

    public Guid Of(TEntity entity) => entityAsId(entity);
}
