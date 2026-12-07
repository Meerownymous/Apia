namespace Apia.Identity;

/// <summary>
/// Envelope for Identity
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public abstract class IdentityEnvelope<TEntity> : IIdentity<TEntity>
{
    private readonly IIdentity<TEntity> inner;

    /// <summary>The identity that answers as the one given.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) => this.inner = inner;

    public Guid Of(TEntity entity) => inner.Of(entity);
}
