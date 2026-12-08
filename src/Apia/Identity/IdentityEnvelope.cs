namespace Apia.Identity;

/// <summary>
/// Envelope for Identity
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public abstract class IdentityEnvelope<TEntity> : IIdentity<TEntity>
{
    private readonly Func<TEntity, Guid> inner;

    /// <summary>The identity that answers as the given lambda does.</summary>
    public IdentityEnvelope(Func<TEntity, Guid> inner) => this.inner = inner;

    /// <summary>The identity that answers as the one given.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) : this(inner.Of) { }

    public Guid Of(TEntity entity) => inner(entity);
}
