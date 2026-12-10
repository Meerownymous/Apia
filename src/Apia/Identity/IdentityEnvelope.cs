namespace Apia.Identity;

/// <summary>An identity that answers as the given function does.</summary>
public abstract class IdentityEnvelope<TEntity>(Func<TEntity, Guid> entityAsId) : IIdentity<TEntity>
{
    /// <summary>The identity that answers as the one given.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) : this(inner.Of) { }

    /// <summary>The identity that answers as the one the given function makes, once, when it is first asked.</summary>
    public IdentityEnvelope(Func<IIdentity<TEntity>> inner)
        : this(
            new Lazy<IIdentity<TEntity>>(inner)
        )
    {
    }

    private IdentityEnvelope(Lazy<IIdentity<TEntity>> inner) : this(entity => inner.Value.Of(entity)) { }

    public Guid Of(TEntity entity) => entityAsId(entity);
}
